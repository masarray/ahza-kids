"""Exact source and seam checks for M9 assets, plus native world/pedal evidence."""
from pathlib import Path
import hashlib,json,sys
from PIL import Image,ImageChops
root=Path("Assets/AhzaKids/WorldV2/Resources/AhzaWorldV2")
m=json.loads(Path("docs/M9-world-assets.json").read_text())
assert len(m["assets"])==15
for a in m["assets"]:
    p=root/(a["key"]+".png");data=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()==a["sha"],p
    im=Image.open(p).convert("RGBA");assert im.size==(a["width"],a["height"]) and im.getbbox(),p
    if a["key"].endswith(("-far","-middle")):
        bad=0
        for y in range(im.height):
            x,z=im.getpixel((0,y)),im.getpixel((im.width-1,y))
            if max(x[3],z[3])>10 and max(abs(x[i]-z[i]) for i in range(4))>20:bad+=1
        assert bad<=8,(a["key"],bad)
if "--native" in sys.argv:
    out=Path("Qualification/out")
    images=[Image.open(out/(n+".png")).convert("RGB") for n in ("M9Destinations","M9City","M9Coast","M9Recycling")]
    assert all(i.size==(1600,900) for i in images)
    assert all(len(i.getcolors(2000000))>100 for i in images)
    assert ImageChops.difference(images[1].crop((0,180,1600,550)),images[2].crop((0,180,1600,550))).getbbox()
print("M9 exact-source and world asset gates PASS")
