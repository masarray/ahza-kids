"""V14 asset integrity, transparency and garment-only colorway admission."""
import colorsys
import hashlib
import json
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parents[1]
base = root / "Assets/AhzaKids/WorldV2/Resources/AhzaWorldV2"
spec = json.loads((root / "docs/v14-roadside-fashion.json").read_text())


def check_colorway(old, new, name, look, standing):
    assert old.mode == new.mode == "RGBA"
    assert old.size == new.size
    assert old.getchannel("A").tobytes() == new.getchannel("A").tobytes(), "alpha changed"
    head = 146 if standing else 206
    assert old.crop((0, 0, old.width, head)).tobytes() == new.crop((0, 0, new.width, head)).tobytes(), "head changed"
    count = 0
    limit = 251 if name == "musang" else 241 if look else 227
    mode = ("red", "purple")[look] if name == "kitten" else ("blue", "red")[look]
    for index, (before, after) in enumerate(zip(old.getdata(), new.getdata())):
        if before == after:
            continue
        x, y = index % old.width, index // old.width
        r, g, b, alpha = before
        assert alpha and y >= head, (name, look, x, y, "non-garment pixel")
        if standing:
            assert 140 <= x <= 282 and y < limit, (name, look, x, y, "outside standing garment")
        elif name == "musang" and look == 1:
            assert not (165 <= x < 260 and 206 <= y < 216), (name, look, x, y, "muzzle/tongue changed")
        h, _, s = colorsys.rgb_to_hls(r / 255, g / 255, b / 255)
        h *= 360
        if mode == "red":
            valid = min(h, 360 - h) < 17.01 and s > .179 and r - g > 13
        elif mode == "purple":
            valid = 234.99 < h < 309.01 and s > .099 and b - r > 2
        else:
            valid = 184.99 < h < 252.01 and s > .149 and b - r > 10
        assert valid, (name, look, x, y, before, "source pixel is not garment hue")
        count += 1
    assert count > 500, "no meaningful fabric change"
    return count


for item in spec["assets"]:
    path = base / "LookV14" / (item["name"] + ".png")
    raw = path.read_bytes()
    assert hashlib.sha1(b"blob " + str(len(raw)).encode() + b"\0" + raw).hexdigest() == item["sha"], path
    with Image.open(path) as image:
        assert image.mode == "RGBA" and image.size == (item["w"], item["h"]), path
        assert image.getpixel((0, 0))[3] == 0, path
        if item["name"] == "invitation-icons":
            for i in range(4):
                x, y = i % 2 * 768, i // 2 * 512
                cell = image.crop((x, y, x + 768, y + 512)).getchannel("A")
                assert cell.getbbox() and sum(cell.histogram()[200:]) > 10000
        if item["name"].endswith("-collection"):
            name = item["name"].split("-")[0]
            with Image.open(base / "LookV9" / (name + ".png")) as standing, Image.open(base / "LookV9" / ("driver-" + name + "-v11.png")) as driving:
                for i, original in enumerate((0, 2)):
                    old = standing.crop((0, original * 384, 384, (original + 1) * 384))
                    new = image.crop((i * 384, 0, (i + 1) * 384, 384))
                    count = check_colorway(old, new, name, i, True)
                    for e in range(4):
                        old = driving.crop((e * 320, original * 320, (e + 1) * 320, (original + 1) * 320))
                        new = image.crop((e * 320, 384 + i * 320, (e + 1) * 320, 704 + i * 320))
                        count += check_colorway(old, new, name, i, False)
                    assert count == item["changed"][i], (name, i, count, item["changed"][i])
print("V14 PNG integrity, original pose/alpha, garment-only color and protected muzzle PASS")
