"""Native customized-car raster evidence; keep M4.1 rest parity intact."""
from pathlib import Path
from PIL import Image, ImageChops
out=Path("Qualification/out")
rest=Image.open(out/"UnityRest.png").convert("RGB")
pose=Image.open(out/"GameplayPose.png").convert("RGB")
assert rest.size==pose.size==(1600,900)
diff=ImageChops.difference(rest,pose)
worst=ImageChops.lighter(ImageChops.lighter(*diff.split()[:2]),diff.split()[2])
changed=sum(worst.histogram()[9:])
assert 5000<changed<500000, f"Unexpected gameplay pixel changes {changed}"
for name,box,minimum in [("body",(780,440,1050,510),500),("rear wheel",(610,520,770,675),300),("front wheel",(1070,520,1230,675),300)]:
    count=sum(worst.crop(box).histogram()[9:])
    assert count>minimum, f"{name} native raster did not change: {count}"
assert (out/"InteractiveGenerated.prefab").stat().st_size>0
diff.save(out/"GameplayPose-diff.png")
print(f"M4.3 native gameplay raster: {changed} changed pixels")
