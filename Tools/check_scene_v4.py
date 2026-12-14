"""Check exact-source registered gameplay art and the unblended periodic meadow."""
from pathlib import Path
import hashlib,json
from PIL import Image
m=json.loads(Path("docs/premium-scene-v4.json").read_text())
assert len(m["assets"])==17 and len({a["key"] for a in m["assets"]})==17
for a in m["assets"]:
    p=Path(a["path"]);data=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()==a["sha"],p
    with Image.open(p) as im:
        assert im.mode=="RGBA" and im.size==(a["width"],a["height"]),p
        alpha=im.getchannel("A")
        assert alpha.getextrema()[1]>128,p
        if a["key"].startswith("premium-"):
            w,h=im.size
            assert all(alpha.getpixel(pt)<=8 for pt in ((0,0),(w-1,0),(0,h-1),(w-1,h-1))),p
            assert alpha.getbbox() is not None,p
    meta=p.with_suffix(".png.meta").read_text()
    assert "guid: "+a["guid"] in meta and "spritePixelsToUnits: 100" in meta and "spriteMeshType: 0" in meta,p
p=Path("Assets/AhzaKids/WorldV2/Resources/AhzaWorldV2/premium-meadow-middle.png")
with Image.open(p) as im:
    px=im.load()
    for x1,x2 in ((0,1599),(799,800)):
        bad=sum(max(px[x1,y][3],px[x2,y][3])>10 and max(abs(a-b) for a,b in zip(px[x1,y],px[x2,y]))>20 for y in range(900))
        assert bad<=8,("meadow seam",x1,x2,bad)
print("Scene V4: 17 exact registered assets and both meadow joins PASS")
