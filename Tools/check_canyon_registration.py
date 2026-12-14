"""Validate the exact admitted CGI ramp and independently sampled rail pixels."""
import hashlib
import json
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parents[1]
spec = json.loads((root / "docs/terrain-v13-art.json").read_text())["canyonRamp"]
path = root / "Assets/AhzaKids/WorldV2/Resources/AhzaWorldV2/TerrainV13/canyon-launch-ramp-3d.png"
raw = path.read_bytes()
assert hashlib.sha1(b"blob " + str(len(raw)).encode() + b"\0" + raw).hexdigest() == spec["sha"]
with Image.open(path) as im:
    assert im.mode == "RGBA" and im.size == (1536, 864)
    assert im.getpixel((0, 0))[3] == 0
    samples = spec["railSamplesTopOrigin"]
    assert len(samples) == 16 and samples[0] == spec["entryTopOrigin"] and samples[-1] == spec["lipTopOrigin"]
    for (x, y), (nx, ny) in zip(samples, samples[1:]):
        assert nx > x and ny <= y
    # Interior points identify the actual bright near-side steel rail; not an arbitrary curve.
    for x, y in samples[2:-1]:
        pixels = [im.getpixel((x, yy)) for yy in range(y-3, y+4)]
        assert any(a > 230 and (r+g+b)/3 > 190 for r,g,b,a in pixels), (x,y)
print("Canyon PNG hash, RGBA and measured rail samples PASS")
