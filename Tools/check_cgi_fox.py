"""Exact-source alpha and cell admission for the second CGI driver."""
import hashlib,json
from pathlib import Path
from PIL import Image
m=json.loads(Path("docs/premium-fox-v7.json").read_text())
assert m["schema"]==1 and len(m["assets"])==3
imgs={}
for a in m["assets"]:
    p=Path(a["path"]); b=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(b)).encode()+b"\0"+b).hexdigest()==a["sha"],p
    with Image.open(p) as im:
        assert im.mode=="RGBA" and im.size==(a["w"],a["h"]),p
        alpha=im.getchannel("A");imgs[a["name"]]=alpha
        assert alpha.getextrema()[0]==0 and alpha.getbbox(),p
        assert all(alpha.getpixel(q)==0 for q in ((0,0),(a["w"]-1,0),(0,a["h"]-1),(a["w"]-1,a["h"]-1))),p
    meta=p.with_suffix(".png.meta").read_text()
    assert "guid: "+a["guid"] in meta and "spritePixelsToUnits: 100" in meta
def cell(a,x,y,w,h,minimum):
    c=a.crop((x,y,x+w,y+h))
    assert sum(c.histogram()[128:])>=minimum,(x,y,w,h)
    assert c.getextrema()[0]==0
for col in range(5): cell(imgs["fox-parts"],120*col,0,120,110,100)
for row in range(3):
    for col in range(6): cell(imgs["fox-wardrobe"],120*col,110*row,120,110,35)
cell(imgs["standing-wardrobe"],0,0,240,320,4000)
print("Fox V7: registered alpha atlas, independent body/head/paw and wardrobe cells PASS")
