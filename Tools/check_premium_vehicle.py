"""Verify exact V3 export bytes and registered neutral materials."""
import hashlib,json,re,sys
from pathlib import Path
from PIL import Image,ImageChops,ImageFilter
m=json.loads(Path("docs/premium-vehicle-v3.json").read_text())
root=Path("Assets/AhzaKids/FleetV1/Resources/AhzaFleet")
c=json.loads((root/"catalog.json").read_text())
vehicles={v["id"]:v for v in c["vehicles"]}
services={"police","ambulance","fire"}
expected={i+"-"+part for i in vehicles for part in ("coat","glass")}
expected|={i+"-trim" for i in vehicles if i not in services}
expected|={"service-"+i+"-"+p for i in services for p in ("red","blue")}
expected|={"open-"+i for i in ("city","rally","speed","pickup")}
expected|={"wheel-road","wheel-monster","contact-shadow"}
assert len(m["assets"])==40 and {a["key"] for a in m["assets"]}==expected
assert len({a["guid"] for a in m["assets"]})==40
imgs={}
for a in m["assets"]:
    p=Path(a["path"]);data=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()==a["sha"],p
    with Image.open(p) as im:
        assert im.mode=="RGBA" and im.size==(a["width"],a["height"]),p
        imgs[a["key"]]=im.copy()
    alpha=imgs[a["key"]].getchannel("A")
    assert alpha.getextrema()[0]==0 and alpha.getextrema()[1]>=30,p
    w,h=alpha.size
    assert all(alpha.getpixel(pt)==0 for pt in ((0,0),(w-1,0),(0,h-1),(w-1,h-1))),p
    meta=p.with_suffix(".png.meta").read_text()
    for setting in ("guid: "+a["guid"],"spritePixelsToUnits: 100","spriteMeshType: 0","spritePivot: {x: 0.5, y: 0.5}","buildTarget: Android","textureFormat: 47","nPOTScale: 0"):
        assert setting in meta,(p,setting)
for i,v in vehicles.items():
    mask=Image.open(root/i/"paint-mask.png").convert("RGBA").getchannel("A")
    coat=imgs[i+"-coat"].getchannel("A")
    allowed=mask.point(lambda x:255 if x else 0).filter(ImageFilter.MaxFilter(5))
    outside=ImageChops.multiply(coat,ImageChops.invert(allowed))
    assert outside.getextrema()[1]<=8,(i,"coat outside registered paint silhouette")
    for x in (v["rearX"],v["frontX"]):
        assert coat.getpixel((x,c["axleY"]))<=8,(i,"coat at axle center")
    print(i,"neutral clear coat registered to original paint mask")
for i,limit in (("police",100),("ambulance",50),("fire",45)):
    a=imgs["service-"+i+"-red"].convert("RGB")
    b=imgs["service-"+i+"-blue"].convert("RGB")
    d=ImageChops.difference(a,b)
    bbox=ImageChops.lighter(ImageChops.lighter(*d.split()[:2]),d.split()[2]).point(lambda x:255 if x>16 else 0).getbbox()
    assert bbox and bbox[2]-bbox[0]<=110 and bbox[3]<=limit,(i,bbox)
for key,margin in (("wheel-road",5),("wheel-monster",2)):
    alpha=imgs[key].getchannel("A");w,h=alpha.size
    bbox=alpha.point(lambda x:255 if x>16 else 0).getbbox()
    assert all(abs(a-b)<=2 for a,b in zip(bbox,(margin,margin,w-margin,h-margin))),(key,bbox)
shadow=imgs["contact-shadow"].getchannel("A")
assert shadow.getpixel((256,48))>shadow.getpixel((20,48)),"shadow falloff"
if "--native" in sys.argv:
    names=["FIELD148-"+i+"-"+p for i in vehicles for p in ("rest","suspension")]
    names+=["FIELD148-"+i+"-blue" for i in services]
    names+=["PremiumVehiclePaint-"+i for i in ("city","ambulance","monster")]
    for name in names:
        p=Path("Qualification/out")/(name+".png")
        with Image.open(p) as im:
            assert im.size==(1600,900) and len(im.convert("RGB").getcolors(2000000))>100,p
print("Premium Vehicle V3: 40 exact PNGs, registration and material gates PASS")
