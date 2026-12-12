"""Exact source, tile seam and native journey raster gates."""
from pathlib import Path
import hashlib,json,sys
from PIL import Image,ImageChops
root=Path("Assets/AhzaKids/WorldV1/Resources/AhzaWorld")
m=json.loads(Path("docs/M8-world-assets.json").read_text())
assert len(m["assets"])==11
for a in m["assets"]:
    p=root/(a["key"]+".png");data=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()==a["sha"],p
    im=Image.open(p).convert("RGBA");assert im.size==(a["width"],a["height"]) and im.getbbox(),p
    if a["key"] in ("far","middle","road"):
        diff=ImageChops.difference(im.crop((0,0,1,im.height)),im.crop((im.width-1,0,im.width,im.height)))
        # Ignore transparent RGB and single pixel AA differences at analytic endpoints.
        left=im.load();bad=0
        for y in range(im.height):
            x,z=left[0,y],left[im.width-1,y]
            if max(x[3],z[3])>10 and max(abs(x[i]-z[i]) for i in range(4))>20:bad+=1
        assert bad<=8,(a["key"],bad)
        print(a["key"],"seam pixels differing beyond tolerance",bad)
if "--native" in sys.argv:
    out=Path("Qualification/out")
    imgs=[Image.open(out/(n+".png")).convert("RGB") for n in ("MeadowRide","MeadowScrolled","FleetWashDirty","FleetWashClean")]
    assert all(i.size==(1600,900) for i in imgs)
    assert all(len(i.getcolors(2000000))>100 for i in imgs)
    def change(a,b,box):
        d=ImageChops.difference(a.crop(box),b.crop(box));r,g,b=d.split();return sum(ImageChops.lighter(ImageChops.lighter(r,g),b).histogram()[16:])
    assert change(imgs[0],imgs[1],(0,180,1600,620))>30000,"Scrolling not visible"
    assert change(imgs[2],imgs[3],(330,180,1270,650))>2000,"Washing not visible"
    print("Meadow native scrolling and wash raster PASS")
print("World V1 exact-source assets PASS")
