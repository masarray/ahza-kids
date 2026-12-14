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

# V11 fit is a separate presentation registration. Original V5 master and hashes remain immutable.
fit=json.loads((root/"fit-v11.json").read_text())
assert fit["schema"]==1 and len(fit["vehicles"])==len(c["vehicles"])
for v,f in zip(c["vehicles"],fit["vehicles"]):
    assert f["id"]==v["id"]
    assert 60<=f["wheelRadius"]<=v["wheelRadius"],f
    w=f["window"];p=f["seat"]
    # Driver width belongs to the visible cabin, not a forced enlargement over V5.
    assert 45<=f["driverWidth"]<=1.55*(w["w"]-w["y"]),f
    assert w["x"]<p["x"]<w["z"] and w["y"]<p["y"]<w["w"],f
    assert p["y"]<f["sill"]<=w["w"],f
    if v["id"] in ("speed","sports"):
        assert f["driverWidth"]>=85,f
    assert w["z"]-w["x"]>=60 and w["w"]-w["y"]>=35,f
    ay=f.get("axleY",c["groundY"]+v["bodyLift"]-v["wheelRadius"])
    exterior=ImageChops.lighter(ImageChops.lighter(imgs[v["id"],"body"].getchannel("A"),imgs[v["id"],"trim"].getchannel("A")),imgs[v["id"],"glass"].getchannel("A"))
    for x in (f.get("rearX",v["rearX"]),f.get("frontX",v["frontX"])):
        crown=next((y for y in range(ay,max(0,ay-v["wheelRadius"]-45),-1) if exterior.getpixel((x,y))>=128),None)
        assert crown is not None
        if "axleY" in f:
            # Independently compare the center and size to the actual transparent
            # arch over its upper half, rather than only checking crown clearance.
            import math
            radius=f["wheelRadius"]
            for dy in (-int(radius*.75),-int(radius*.5),-int(radius*.25),0):
                y=ay+dy
                assert exterior.getpixel((x,y))<128,(v["id"],x,y)
                left=right=x
                while left>0 and exterior.getpixel((left-1,y))<128:left-=1
                while right<899 and exterior.getpixel((right+1,y))<128:right+=1
                expected=math.sqrt(radius*radius-dy*dy)
                assert abs((left+right)/2-x)<=4,(v["id"],x,y,left,right)
                assert -3<=((right-left)/2-expected)<=11,(v["id"],x,y,left,right,expected)
            assert -1<=ay-radius-crown<=9,(v["id"],x,crown,ay-radius)
        elif v["id"]!="monster": assert ay-f["wheelRadius"]>=crown+2,(v["id"],x,crown,ay-f["wheelRadius"])
print("V11 per-car wheel crown clearance and cabin registration PASS")
shop=Path("Assets/AhzaKids/WorldV2/Resources/AhzaWorldV2/LookV9/boutique-exterior.png")
data=shop.read_bytes()
assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()=="ab31a7f7ea8c3e7d2c85afe0028906d27765fc69"
with Image.open(shop) as im:
    assert im.size==(1024,1024)
    rgb=im.convert("RGB")
    for pt in ((0,0),(1023,0),(0,1023),(1023,1023)):
        rr,gg,bb=rgb.getpixel(pt);assert rr>180 and bb>180 and gg<70,(pt,rr,gg,bb)
print("V11 exact-source boutique storefront master PASS")

# Exact Figma roadside service master; the editor extracts three registered cells.
service=Path("Assets/AhzaKids/WorldV2/Resources/AhzaWorldV2/LookV9/roadside-services.png")
data=service.read_bytes()
assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()=="6333ecfcc3f1f10c7b9400e7e0ca0f8ea2f9d7ef"
with Image.open(service) as im:
    assert im.size==(1536,1024) and im.mode=="RGBA"
    for left,right in ((0,512),(512,1000),(1000,1536)):
        assert len(im.crop((left,214,right,754)).convert("RGB").getcolors(1000000))>1000
print("Exact roadside wash/workshop/dealer master and three distinct cells PASS")

# V12 compact side-view beacons: actual derived pixels, not only sprite names or phase flags.
beacon=json.loads(Path("docs/compact-service-beacons-v12.json").read_text())
assert beacon["schema"]==1 and len(beacon["assets"])==9
for asset in beacon["assets"]:
    path=Path(asset["path"]); data=path.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()==asset["sha"],path
    with Image.open(path) as im: assert im.mode=="RGBA" and im.size==(900,400),path
for car,s in beacon["spec"].items():
    red=Image.open(root/car/"compact-trim-red.png").convert("RGBA")
    blue=Image.open(root/car/"compact-trim-blue.png").convert("RGBA")
    assert ImageChops.difference(red.getchannel("A"),blue.getchannel("A")).getbbox() is None,car
    d=ImageChops.difference(red.convert("RGB"),blue.convert("RGB")).getbbox(); x1,y1,x2,y2=s["box"]
    assert d and x1<=d[0]<d[2]<=x2 and y1<=d[1]<d[3]<=y2, (car,d)
    assert d[2]-d[0]<=40 and d[3]-d[1]<=27,car
    for phase,im in (("red",red),("blue",blue)):
        pixels=list(im.crop((x1,y1,x2,y2)).getdata())
        bright=sum(1 for rr,gg,bb,aa in pixels if aa>=180 and (rr>=180 and rr>bb*1.5 if phase=="red" else bb>=180 and bb>rr*1.5))
        opposite=sum(1 for rr,gg,bb,aa in pixels if aa>=180 and (bb>=150 and bb>rr*1.5 if phase=="red" else rr>=150 and rr>bb*1.5))
        assert bright>=100 and opposite<=5,(car,phase,bright,opposite)
    original=imgs[car,"trim"].copy(); edited=red.copy()
    for box in (s["cut"],s.get("rear")):
        if box: original.paste((0,0,0,0),box); edited.paste((0,0,0,0),box)
    assert original.tobytes()==edited.tobytes(),car
    if s.get("rear"):
        for key in ("body","paint-mask","coat"):
            original=imgs[car,key].copy(); original.paste((0,0,0,0),s["rear"])
            assert original.tobytes()==Image.open(root/car/("compact-"+key+".png")).tobytes(),key
print("V12 compact red/blue same-position lens, source preservation and single roof lamp PASS")
