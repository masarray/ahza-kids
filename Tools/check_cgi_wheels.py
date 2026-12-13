"""Exact-source V6 wheel pack admission; no legacy asset replacement."""
import hashlib,json
from pathlib import Path
from PIL import Image
m=json.loads(Path("docs/premium-wheel-v6.json").read_text())
assert m["schema"]==1 and m["size"]==256 and len(m["assets"])==12
assert len({a["guid"] for a in m["assets"]})==12 and len({a["name"] for a in m["assets"]})==12
for a in m["assets"]:
    p=Path(a["path"]); b=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(b)).encode()+b"\0"+b).hexdigest()==a["sha"],p
    with Image.open(p) as im:
        assert im.mode=="RGBA" and im.size==(256,256),p
        alpha=im.getchannel("A")
        mask=alpha.point(lambda v:255 if v>128 else 0)
        x,y,X,Y=mask.getbbox()
        assert [x,y,X,Y]==a["bounds"],p
        assert 235<=X-x<=250 and 235<=Y-y<=250,p
        assert abs(x+X-256)<=5 and abs(y+Y-256)<=5,p
        assert sum(mask.histogram()[255:])>33000,p
        assert all(alpha.getpixel(q)==0 for q in ((0,0),(255,0),(0,255),(255,255))),p
        assert alpha.getpixel((128,128))==255,p
        # The body must never show through specular metal highlights or the inner tire.
        radius=a["diameter"]*.5*.86
        pixels=alpha.load()
        assert all(pixels[x,y]>=245 for y in range(256) for x in range(256)
                   if (x-127.5)**2+(y-127.5)**2<=radius**2),p
        assert .24<=a["rimRadius"]<=.39 and a["diameter"]==max(X-x,Y-y),p
    meta=p.with_suffix(".png.meta").read_text()
    for s in ("guid: "+a["guid"],"spritePixelsToUnits: 100","spriteMeshType: 0","spritePivot: {x: 0.5, y: 0.5}"):
        assert s in meta,(p,s)
    print(a["name"],"exact PNG and wheel registration PASS")
print("V6a: 12 wheel sprites PASS")
