"""Check 2x registered CGI character pack, independent garment cells and original pose space."""
import hashlib,json
from pathlib import Path
from PIL import Image
m=json.loads(Path("docs/premium-character-v6.json").read_text())
assert m["schema"]==1 and m["scale"]==2 and len(m["assets"])==6
assert len({a["guid"] for a in m["assets"]})==6
imgs={}
for a in m["assets"]:
    p=Path(a["path"]); b=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(b)).encode()+b"\0"+b).hexdigest()==a["sha"],p
    with Image.open(p) as im:
        assert im.mode=="RGBA" and im.size==(a["w"],a["h"]),p
        imgs[a["name"]]=im.getchannel("A")
    alpha=imgs[a["name"]]
    assert alpha.getbbox() and alpha.getextrema()[0]==0,p
    assert all(alpha.getpixel(q)==0 for q in ((0,0),(a["w"]-1,0),(0,a["h"]-1),(a["w"]-1,a["h"]-1))),p
    meta=p.with_suffix(".png.meta").read_text()
    for s in ("guid: "+a["guid"],"spritePixelsToUnits: 200","spriteMeshType: 0","spritePivot: {x: 0.5, y: 0.5}"):
        assert s in meta,(p,s)
def cell(alpha,x,y,w,h,minimum):
    c=alpha.crop((2*x,2*y,2*(x+w),2*(y+h)))
    assert sum(c.histogram()[128:])>=minimum,(x,y,w,h)
    assert c.getbbox() is not None
for n in ("driver-head-happy","driver-head-blink"):
    cell(imgs[n],14,2,82,74,8000)
cell(imgs["driver-torso"],23,61,65,40,1800)
cell(imgs["driver-paw"],39,70,65,32,700)
a=imgs["driver-wardrobe-atlas"]
for row in range(3):
    for col in range(6):cell(a,col*120,row*110,120,110,200)
assert a.crop((0,660,1440,880)).getbbox() is None
a=imgs["standing-wardrobe-atlas"]
cell(a,0,0,240,320,30000)
for row in range(3):
    for col in range(1,4):cell(a,col*240,row*320,240,320,1200)
assert a.crop((0,640,480,1920)).getbbox() is None
print("V6b: 6 exact registered 2x PNGs, 18 seated garment/expression cells, 9 standing clothing cells and standing body PASS")

# V8: both anatomical variants must be admitted together.
m8=json.loads(Path("docs/premium-wardrobe-v8.json").read_text())
assert len(m8["assets"])==2 and {a["id"] for a in m8["assets"]}=={"kitten","musang"}
for a in m8["assets"]:
    p=Path(a["path"]);b=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(b)).encode()+b"\0"+b).hexdigest()==a["sha"]
    with Image.open(p) as im:
        assert im.mode=="RGBA" and im.size==(1920,1280)
        for row in range(2):
            for col in range(4):
                alpha=im.getchannel("A").crop((col*480,row*640,(col+1)*480,(row+1)*640))
                assert sum(alpha.histogram()[128:])>12000,(a["id"],row,col)
                assert alpha.crop((0,0,480,240 if row==0 else 400)).getbbox() is None
    assert "spritePixelsToUnits: 200" in p.with_suffix(".png.meta").read_text()
print("Wardrobe V8: 16 registered anatomical halves with separate character textures PASS")

assert len(m8["detailAssets"])==4 and {(a["id"],a["kind"]) for a in m8["detailAssets"]}=={(c,k) for c in ("kitten","musang") for k in ("driver","shoes")}
for a in m8["detailAssets"]:
    p=Path(a["path"]);b=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(b)).encode()+b"\0"+b).hexdigest()==a["sha"]
    with Image.open(p) as im:
        assert im.mode=="RGBA" and im.size==(a["w"],a["h"])
        cols,rows=(5,4) if a["kind"]=="driver" else (4,3)
        w,h=im.width//cols,im.height//rows
        for row in range(rows):
            for col in range(cols):
                alpha=im.getchannel("A").crop((col*w,row*h,(col+1)*w,(row+1)*h))
                assert alpha.getextrema()==(0,255) and sum(alpha.histogram()[128:])>400,(a["id"],a["kind"],row,col)
                assert all(alpha.getpixel(q)==0 for q in ((0,0),(w-1,0),(0,h-1),(w-1,h-1)))
    assert "guid: "+a["guid"] in p.with_suffix(".png.meta").read_text() and "spritePixelsToUnits: "+str(a["ppu"]) in p.with_suffix(".png.meta").read_text()
print("Wardrobe V8 detail: 40 face/accessory/seated cells and 24 anatomically fitted shoe pairs PASS")
