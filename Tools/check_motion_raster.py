"""Check actual Unity pose evidence without relaxing the canonical rest parity gate."""
from pathlib import Path
from PIL import Image, ImageChops
out=Path("Qualification/out")
rest=Image.open(out/"UnityRest.png").convert("RGB")
pose=Image.open(out/"MotionPose.png").convert("RGB")
assert rest.size==pose.size==(1600,900), "Unexpected raster dimensions"
diff=ImageChops.difference(rest,pose)
worst=ImageChops.lighter(ImageChops.lighter(*diff.split()[:2]),diff.split()[2])
changed=sum(worst.histogram()[9:])
# Background/controls must remain static; only the vehicle/driver may move.
left=worst.crop((0,0,390,900))
right=worst.crop((1380,0,1600,900))
assert sum(left.histogram()[9:])+sum(right.histogram()[9:])==0, "Motion leaked into static environment"
assert 1000<changed<400000, f"Unexpected changed-pixel count: {changed}"
assert (out/"MotionGenerated.prefab").stat().st_size>0, "Native motion prefab missing"
diff.save(out/"MotionPose-diff.png")
print(f"M4.2 native motion raster: {changed} changed pixels; environment preserved")
