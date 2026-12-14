"""Check actual admitted PNG bytes, alpha, loop boundary and native evidence."""
from pathlib import Path
import hashlib,json,sys
from PIL import Image
m=json.loads(Path("docs/premium-runtime-v1.json").read_text())
assert len(m["assets"])==16
assert len({a["name"] for a in m["assets"]})==16
assert {f"premium-{w}-{l}" for w in ("meadow","city","coast","mountain","snow","rain","desert") for l in ("far","middle")} <= {a["name"] for a in m["assets"]}
for a in m["assets"]:
    p=Path(a["path"]);data=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()==a["sha"],p
    with Image.open(p) as raw:
        assert raw.mode=="RGBA" and raw.size==(a["width"],a["height"]),p
        im=raw.copy()
    alpha=im.getchannel("A");lo,hi=alpha.getextrema()
    assert hi>=250 and (lo>=250 if a["alpha"]=="opaque" else lo==0),p
    if a["width"]==1600:
        px=im.load()
        bad=sum(max(px[0,y][3],px[1599,y][3])>10 and max(abs(x-z) for x,z in zip(px[0,y],px[1599,y]))>20 for y in range(900))
        assert bad<=8,(p,bad)
        print(a["name"],"edge mismatch rows",bad)
    if a["name"]=="premium-road":
        assert alpha.crop((0,0,1600,600)).getbbox() is None,"Road must not occlude scene"
        assert alpha.crop((0,690,1600,770)).getextrema()[0]>=250,"Road contact band"
    if a["name"]=="premium-motion-tree":
        assert all(alpha.getpixel(pt)==0 for pt in [(0,0),(519,0),(0,559),(519,559)])
    meta=p.with_suffix(".png.meta").read_text()
    assert "spritePixelsToUnits: 100" in meta and "spriteMeshType: 0" in meta and "buildTarget: Android" in meta,p
if "--native" in sys.argv:
    for i in range(7):
        p=Path(f"Qualification/out/PremiumWorld{i}.png")
        with Image.open(p) as im:
            assert im.size==(1600,900) and len(im.convert("RGB").getcolors(2000000))>100,p
print("Premium runtime: exact PNG identity, alpha, loop boundary and registration PASS")
