"""Ensure wash activity changes the registered vehicle surface, not the environment."""
from pathlib import Path
from PIL import Image, ImageChops
out=Path("Qualification/out")
dirty=Image.open(out/"WashDirty.png").convert("RGB")
clean=Image.open(out/"WashClean.png").convert("RGB")
assert dirty.size==clean.size==(1600,900)
diff=ImageChops.difference(dirty,clean)
worst=ImageChops.lighter(ImageChops.lighter(*diff.split()[:2]),diff.split()[2])
changed=sum(worst.crop((475,420,1335,620)).histogram()[13:])
assert changed>3000, f"Insufficient native cleaned pixels: {changed}"
assert sum(worst.crop((0,0,390,900)).histogram()[13:])==0, "Wash modified left environment"
diff.save(out/"Wash-diff.png")
print(f"M7b native washed body raster: {changed} changed pixels")
