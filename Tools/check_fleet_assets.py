"""Validate exact Figma PNG registration and independent body/mask geometry."""
import hashlib,json
from pathlib import Path
from PIL import Image,ImageChops
root=Path("Assets/AhzaKids/FleetV1/Resources/AhzaFleet")
c=json.loads((root/"catalog.json").read_text())
assert c["schema"]==1 and c["ppu"]==100 and (c["width"],c["height"])==(900,400)
assert c["groundY"]-c["axleY"]==c["wheelRadius"]==75
assert len(c["vehicles"])==10 and len({v["id"] for v in c["vehicles"]})==10
def check(p,sha,size):
    data=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()==sha,p
    im=Image.open(p).convert("RGBA")
    assert im.size==size and im.getchannel("A").getbbox(),p
    return im
wheel=check(root/"wheel.png",c["wheel"]["blob"],(160,160))
for v in c["vehicles"]:
    imgs=[check(root/v["id"]/(part+".png"),sha,(900,400)) for part,sha in zip(("body","paint-mask","shading","glass","trim"),v["blobs"])]
    a,b=imgs[0].getchannel("A"),imgs[1].getchannel("A")
    assert ImageChops.difference(a,b).getbbox() is None, v["id"]+" body/mask alpha mismatch"
    assert 450<=v["frontX"]-v["rearX"]<=550
    for x in (v["rearX"],v["frontX"]): assert a.getpixel((x,c["axleY"]))==0,v["id"]+" wheel center covered"
    for role in ("seat","roof","decal","boost"):
        p=v[role];assert 0<=p["x"]<900 and 0<=p["y"]<400
    print(v["id"],"registered five PNG layers and exact mask")
print("Fleet M9.4: 51 registered PNG assets, 10 vehicles")
