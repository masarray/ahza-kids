"""Verify launcher PNG identity, dimensions, and layer transparency."""
import json,hashlib
from pathlib import Path
from PIL import Image
m=json.loads(Path("docs/launcher-icon.json").read_text())
assert {a["key"] for a in m["assets"]}=={"launcher","adaptive-background","adaptive-foreground"}
for a in m["assets"]:
    p=Path(a["path"]);b=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(b)).encode()+b"\0"+b).hexdigest()==a["sha"],p
    with Image.open(p) as im:
        assert im.size==(512,512) and im.mode=="RGBA",p
        alpha=im.getchannel("A")
        if a["key"]=="adaptive-foreground":
            assert alpha.getpixel((0,0))==0 and alpha.getpixel((256,256))==255,p
        else:
            assert alpha.getextrema()==(255,255),p
    assert "guid: "+a["guid"] in p.with_suffix(".png.meta").read_text(),p
print("Launcher icon: three registered normalized PNG assets PASS")
