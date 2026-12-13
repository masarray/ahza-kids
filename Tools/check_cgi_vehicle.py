"""Verify the new CGI material partition and registered geometry, retaining V3 checks."""
import hashlib,json
from pathlib import Path
from PIL import Image,ImageChops
root=Path("Assets/AhzaKids/WorldV2/Resources/AhzaWorldV2/VehicleV5")
m=json.loads(Path("docs/premium-cgi-v5.json").read_text())
c=json.loads((root/"catalog.json").read_text())
assert c["vehicles"]==m["registrations"] and len(c["vehicles"])==10
assert len(m["assets"])==53 and len({a["guid"] for a in m["assets"]})==53
imgs={}
for a in m["assets"]:
    p=Path(a["path"]);b=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(b)).encode()+b"\0"+b).hexdigest()==a["sha"],p
    with Image.open(p) as im:
        assert im.mode=="RGBA" and im.size==(900,400),p
        imgs[a["id"],a["key"]]=im.copy()
    alpha=imgs[a["id"],a["key"]].getchannel("A")
    assert alpha.getbbox() and alpha.getextrema()[0]==0,p
    assert all(alpha.getpixel(pt)==0 for pt in ((0,0),(899,0),(0,399),(899,399))),p
    meta=p.with_suffix(".png.meta").read_text()
    for s in ("guid: "+a["guid"],"spritePixelsToUnits: 100","spriteMeshType: 0","spritePivot: {x: 0.5, y: 0.5}"):
        assert s in meta,(p,s)
for v in c["vehicles"]:
    i=v["id"]; layers={k:imgs[i,k] for k in ("body","paint-mask","coat","glass","trim")}
    a={k:im.getchannel("A") for k,im in layers.items()}
    assert ImageChops.difference(a["body"],a["paint-mask"]).getbbox() is None,i
    assert sum(a["body"].histogram()[128:])>10000,i
    for x,y in (("body","glass"),("body","trim"),("glass","trim")):
        assert ImageChops.multiply(a[x],a[y]).getbbox() is None,(i,x,y)
    assert ImageChops.subtract(a["coat"],a["body"]).getbbox() is None,i
    r,g,b,_=layers["paint-mask"].split()
    assert ImageChops.difference(r,g).getbbox() is None and ImageChops.difference(r,b).getbbox() is None,i
    ay=c["groundY"]+v["bodyLift"]-v["wheelRadius"]
    exterior=ImageChops.lighter(ImageChops.lighter(a["body"],a["trim"]),a["glass"])
    assert sum(exterior.histogram()[128:])>sum(a["paint-mask"].histogram()[128:]),(i,"care mask must include nonpainted parts")
    for x in (v["rearX"],v["frontX"]):
        # Tire crown must be within 12 px of actual fender arch; compare source geometry, not runtime self-consistency.
        top=ay-v["wheelRadius"]
        arch=next((y for y in range(ay,max(0,top-40),-1) if exterior.getpixel((x,y))>=128),None)
        assert arch is not None and abs(top-arch)<=12,(i,x,top,arch)
    assert 350<v["frontX"]-v["rearX"]<550,i
    for x in (v["rearX"],v["frontX"]):
        for k in ("body","glass","trim"):assert a[k].getpixel((x,ay))==0,(i,k,x,ay)
    if i in ("police","ambulance","fire"):
        blue=imgs[i,"service-blue"]
        assert ImageChops.difference(blue.getchannel("A"),a["trim"]).getbbox() is None,i
        d=ImageChops.difference(blue.convert("RGB"),layers["trim"].convert("RGB")).getbbox()
        assert d and d[2]-d[0]<=178 and d[3]<=v["roof"]["y"]+28,(i,d)
    print(i,"CGI registered mask, separate material, axle and trim PASS")
print("Full CGI V5: 53 exact layer assets PASS")

palm=Path("Assets/AhzaKids/WorldV2/Resources/AhzaWorldV2/premium-motion-palm.png")
data=palm.read_bytes();assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()=="427638552d370e728a23c7ceb762a7a31dbe158b"
with Image.open(palm) as im:
    assert im.size==(620,1024) and im.mode=="RGBA"
    alpha=im.getchannel("A");assert alpha.getextrema()==(0,255) and sum(alpha.histogram()[128:])>150000
    assert all(alpha.getpixel(pt)==0 for pt in ((0,0),(619,0),(0,1023),(619,1023)))
print("CGI palm registered alpha and 10 exterior/axle geometry checks PASS")
