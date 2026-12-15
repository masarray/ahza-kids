"""V14 asset integrity, transparency, and exact original pose preservation."""
import hashlib
import json
from pathlib import Path
from PIL import Image, ImageChops

root = Path(__file__).resolve().parents[1]
base = root / "Assets/AhzaKids/WorldV2/Resources/AhzaWorldV2"
spec = json.loads((root / "docs/v14-roadside-fashion.json").read_text())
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
                cell = image.crop((x, y, x+768, y+512)).getchannel("A")
                assert cell.getbbox() and sum(cell.histogram()[200:]) > 10000
        if item["name"].endswith("-collection"):
            name = item["name"].split("-")[0]
            with Image.open(base / "LookV9" / (name + ".png")) as standing, Image.open(base / "LookV9" / ("driver-" + name + "-v11.png")) as driving:
                for i, original in enumerate((0, 2)):
                    old = standing.crop((0, original*384,384,(original+1)*384))
                    new = image.crop((i*384,0,(i+1)*384,384))
                    def check(old,new,head):
                        assert old.getchannel("A").tobytes() == new.getchannel("A").tobytes(), "alpha changed"
                        assert old.crop((0,0,old.width,head)).tobytes() == new.crop((0,0,new.width,head)).tobytes(), "head changed"
                        diff = ImageChops.difference(old.convert("RGB"),new.convert("RGB")).convert("L")
                        assert sum(diff.histogram()[1:]) > 500, "no meaningful fabric change"
                    check(old,new,146)
                    for e in range(4):
                        old = driving.crop((e*320,original*320,(e+1)*320,(original+1)*320))
                        new = image.crop((e*320,384+i*320,(e+1)*320,704+i*320))
                        check(old,new,206)
print("V14 PNGs, cell registration, unchanged heads/alpha and fabric deltas PASS")
