"""Rendered finish acceptance, not merely changed-pixel count.
Sample three distinct opaque body areas away from trim, windows, wheels and stickers.
"""
from pathlib import Path
from PIL import Image

p=Path("Qualification/out")
regions=[(520,490,590,535),(1020,480,1070,510),(1210,480,1240,510)]
for name,predicate in [
    ("GameplayPose.png",lambda r,g,b:r>g*1.35 and r>b*1.35),
    ("FinishViolet.png",lambda r,g,b:b>r*1.10 and r>g*1.20),
]:
    im=Image.open(p/name).convert("RGB")
    assert im.size==(1600,900),name
    for box in regions:
        pix=list(im.crop(box).getdata())
        ratio=sum(predicate(*c) for c in pix)/len(pix)
        assert ratio>=.85,f"{name} {box}: coherent coat only {ratio:.1%}"
        print(f"{name} {box}: coherent coat {ratio:.1%}")
