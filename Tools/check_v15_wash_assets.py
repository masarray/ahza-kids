"""Require original room, fixed transparent brush matte and unique animation frames."""
import hashlib
import json
from pathlib import Path
from PIL import Image, ImageChops

root = Path(__file__).resolve().parents[1]
base = root / "Assets/AhzaKids/WorldV2/Resources/AhzaWorldV2"
spec = json.loads((root / "docs/v15-auto-wash.json").read_text())
def blob(path):
    raw = path.read_bytes()
    return hashlib.sha1(b"blob " + str(len(raw)).encode() + b"\0" + raw).hexdigest()
assert blob(base / spec["source"]["path"]) == spec["source"]["sha"], "original room changed"
for item in spec["assets"]:
    path = base / "LookV15" / (item["name"] + ".png")
    assert blob(path) == item["sha"], path
    with Image.open(path) as im:
        assert im.mode == "RGBA" and im.size == (item["w"],item["h"]), path
        w,h = item["cell"]
        cells = [im.crop((i%(im.width//w)*w,i//(im.width//w)*h,i%(im.width//w)*w+w,i//(im.width//w)*h+h)) for i in range(item["frames"])]
        for cell in cells:
            a = cell.getchannel("A")
            assert a.getpixel((0,0)) == 0 and sum(a.histogram()[200:]) > 10000, path
        if item["frames"] == 8:
            assert all(c.getchannel("A").tobytes() == cells[0].getchannel("A").tobytes() for c in cells), "unstable roller matte"
            assert len({c.tobytes() for c in cells}) == 8, "duplicate animation phase"
            for i in range(8):
                diff = ImageChops.difference(cells[i].convert("RGB"),cells[(i+1)%8].convert("RGB"))
                assert diff.getbbox() and diff.getbbox()[2] > 30, "roller texture not animated"
        else:
            assert all(c.getchannel("A").getpixel((w//2,h//2)) == 255 for c in cells)
print("V15 original wash source, 8 stable roller phases and 2 repair cells verified")
