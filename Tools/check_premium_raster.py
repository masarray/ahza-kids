"""Verify premium raster master provenance and extract candidate transparent objects.
No candidate road layer is admitted into runtime by this check.
"""
from pathlib import Path
import hashlib
import json
from PIL import Image

manifest = json.loads(Path("docs/premium-raster-v1.json").read_text())
out = Path("Qualification/out/premium-raster")
out.mkdir(parents=True, exist_ok=True)
images = {}
for a in manifest["assets"]:
    p = Path(a["path"])
    data = p.read_bytes()
    assert hashlib.sha1(b"blob " + str(len(data)).encode() + b"\0" + data).hexdigest() == a["sha"], p
    with Image.open(p) as im:
        assert im.format == "PNG" and im.size == (a["width"], a["height"]), p
        assert im.mode == "RGBA", (p, im.mode)
        rgba = im.copy()
    lo, hi = rgba.getchannel("A").getextrema()
    # The raster export can quantize solid pixels to alpha 254. Require
    # near-opaque content and genuine fully transparent background.
    assert hi >= 250, (p, lo, hi)
    if a["alpha"] == "alpha":
        assert lo == 0, (p, "missing transparent pixels")
    else:
        assert lo >= 250, (p, "unexpected transparent pixels")
    images[a["name"]] = rgba

# The art is not yet registered to the 1600x900 runtime strip. Report
# actual edge discontinuities, do not falsely assert seamless tiling.
seams = {}
for name, im in images.items():
    if not name.endswith(("-far", "-mid")):
        continue
    left = im.crop((0, 0, 1, im.height)).getdata()
    right = im.crop((im.width-1, 0, im.width, im.height)).getdata()
    bad = sum(max(x[3], y[3]) > 10 and max(abs(x[i]-y[i]) for i in range(4)) > 20 for x, y in zip(left, right))
    seams[name] = {"edge_rows_over_tolerance": bad, "legacy_limit": 8, "raw_seam_pass": bad <= 8}

# Explicit sheet registration derived from the Figma visual review.
# Preserve alpha, crop each independently; avoid baking a backdrop.
def split(sheet, x_edges, y_edges, names):
    im = images[sheet]
    xs = [round(v * im.width) for v in x_edges]
    ys = [round(v * im.height) for v in y_edges]
    assert len(names) == (len(xs)-1) * (len(ys)-1)
    for i, name in enumerate(names):
        row, col = divmod(i, len(xs)-1)
        box = (xs[col], ys[row], xs[col+1], ys[row+1])
        cell = im.crop(box)
        alpha = cell.getchannel("A")
        bbox = alpha.getbbox()
        assert bbox and alpha.getextrema()[0] == 0, name
        # No high-alpha pixels may be cut at an internal sheet divider.
        # Low-alpha fringe is kept in the export.
        sides = []
        if col: sides.append(alpha.crop((0,0,1,cell.height)))
        if col < len(xs)-2: sides.append(alpha.crop((cell.width-1,0,cell.width,cell.height)))
        if row: sides.append(alpha.crop((0,0,cell.width,1)))
        if row < len(ys)-2: sides.append(alpha.crop((0,cell.height-1,cell.width,cell.height)))
        assert all(side.getextrema()[1] <= 24 for side in sides), (sheet, name, "sheet divider crosses object")
        sprite = cell.crop(bbox)
        padded = Image.new("RGBA", (sprite.width+8, sprite.height+8))
        padded.paste(sprite, (4,4))
        padded.save(out / (name+".png"), optimize=True)

split("meadow-props", [0,252/768,500/768,1], [0,282/512,1],
      ["tree","sunflowers","traffic-cone","moss-rock","shrub","mud-puddle"])
split("garage-tools", [0,142/768,294/768,442/768,615/768,1], [0,1],
      ["wrench","sponge","spray-gun","alloy-wheel","star"])
(out / "seams.json").write_text(json.dumps(seams, indent=2)+"\n")
print("Premium raster: 10 registered masters; 11 transparent candidate sprites extracted; seam metrics reported (not admission).")

if Path("docs/premium-runtime-v1.json").exists():
    import runpy
    runpy.run_path("Tools/check_premium_runtime.py",run_name="__main__")
