"""Exact source and seam checks for M9 assets, plus native world/pedal evidence."""
from pathlib import Path
import hashlib,json,sys
from PIL import Image,ImageChops
root=Path("Assets/AhzaKids/WorldV2/Resources/AhzaWorldV2")
m=json.loads(Path("docs/M9-world-assets.json").read_text())
assert len(m["assets"])==103 and m["locale"]=="id-ID"
for a in m["assets"]:
    p=root/(a["key"]+".png");data=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()==a["sha"],p
    im=Image.open(p).convert("RGBA");assert im.size==(a["width"],a["height"]) and im.getbbox(),p
    if a["key"].endswith(("-far","-middle","-base")):
        bad=0
        for y in range(im.height):
            x,z=im.getpixel((0,y)),im.getpixel((im.width-1,y))
            if max(x[3],z[3])>10 and max(abs(x[i]-z[i]) for i in range(4))>20:bad+=1
        assert bad<=8,(a["key"],bad)
# Verify exact transparent layers and same-position lightbar states, preserving old assets.
for car,limit in (("police",100),("ambulance",50),("fire",45)):
    a=Image.open(root/("service-"+car+"-red.png")).convert("RGBA")
    b=Image.open(root/("service-"+car+"-blue.png")).convert("RGBA")
    assert a.getpixel((0,0))[3]==b.getpixel((0,0))[3]==0,car
    diff=ImageChops.difference(a.convert("RGB"),b.convert("RGB")).getbbox()
    assert diff and diff[3]<=limit and diff[2]-diff[0]<=110, (car,diff)
for kind in ("gas","brake"):
    for part in ("base","face"):
        im=Image.open(root/("mechanical-"+kind+"-"+part+".png")).convert("RGBA")
        assert im.getpixel((0,0))[3]==0,(kind,part)
# Hardware silhouette registration: narrow tall gas, broad short brake; transparent margins.
for kind in ("gas","brake"):
    for part in ("base","face"):
        im=Image.open(root/("alloy-"+kind+"-"+part+".png")).convert("RGBA")
        assert im.getpixel((0,0))[3]==0,(kind,part)
        if part=="face":
            x0,y0,x1,y1=im.getchannel("A").getbbox()
            w,h=x1-x0,y1-y0
            assert (h>w if kind=="gas" else w>h),(kind,w,h)
names={"choose-meadow":"Desa","choose-city":"Kota","choose-coast":"Pantai","destination-heading":"Ayo, mau ke mana?","stage-select":"Pilih mobilmu!","stage-garage":"Ayo hias mobil!","stage-wash":"Ayo cuci mobil!"}
assert all(next(a for a in m["assets"] if a["key"]==k)["text"]==v for k,v in names.items())
fleet=json.loads(Path("Assets/AhzaKids/FleetV1/Resources/AhzaFleet/catalog.json").read_text())
assert len(fleet["vehicles"])==10
for car in fleet["vehicles"]:
    assert next(a for a in m["assets"] if a["key"]=="car-"+car["id"])["text"]==car["name"]
catalog=json.loads((root/"motion-catalog.json").read_text())
assert len(catalog["trees"])==7
for t in catalog["trees"]:
    a=next(a for a in m["assets"] if a["key"]==t["key"])
    assert t=={"key":a["key"],"width":a["width"],"height":a["height"],**a["tree"]}
    assert 0<t["pivotX"]<t["width"] and 0<t["pivotY"]<t["height"]
# The original composed PNGs remain available for exact rest-pose comparison.
for expression in ("happy","blink"):
    result=Image.new("RGBA",(120,110))
    for key in ("driver-torso","driver-head-"+expression,"driver-steering","driver-paw"):
        result=Image.alpha_composite(result,Image.open(root/(key+".png")).convert("RGBA"))
    original=Image.open(root/("driver-"+expression+".png")).convert("RGBA")
    # Separate anti-aliased exports may differ on boundary pixels; do not demand bitwise compositing parity.
    diff=ImageChops.difference(result,original)
    assert sum(sum(i*v for i,v in enumerate(ch.histogram())) for ch in diff.split())/(120*110*4)<4,expression
# Physical feedback art is additive; the original M9 registration remains immutable.
field=json.loads(Path("docs/FIELD-0.14.4-assets.json").read_text())
assert len(field["assets"])==19
for a in field["assets"]:
    p=root/(a["key"]+".png");data=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()==a["sha"],p
    im=Image.open(p).convert("RGBA");assert im.size==(a["width"],a["height"]) and im.getbbox(),p
    if a["key"].endswith("-open-base"):
        assert im.crop((0,0,200,130)).getchannel("A").getbbox() is None,p
    if a["key"].startswith(("snow-","rain-","desert-")):
        bad=0
        for y in range(im.height):
            x,z=im.getpixel((0,y)),im.getpixel((im.width-1,y))
            if max(x[3],z[3])>10 and max(abs(x[i]-z[i]) for i in range(4))>20:bad+=1
        assert bad<=8,(a["key"],bad)
if "--native" in sys.argv:
    for n in ("M144GarageColor","M144GarageWheel","M144GarageSticker","M144Climate4","M144Climate5","M144Climate6"):
        im=Image.open(Path("Qualification/out")/(n+".png")).convert("RGB")
        assert im.size==(1600,900) and len(im.getcolors(2000000))>100,n
    out=Path("Qualification/out")
    images=[Image.open(out/(n+".png")).convert("RGB") for n in ("M9Destinations","M9City","M9Coast","M9Recycling")]
    assert all(i.size==(1600,900) for i in images)
    assert all(len(i.getcolors(2000000))>100 for i in images)
    for n in ("M91SelectID","M91GarageID","M91MotionPose","M91CoastMotion","M91WashID"):
        im=Image.open(out/(n+".png")).convert("RGB")
        assert im.size==(1600,900) and len(im.getcolors(2000000))>100,n
    for n in ("M92CleanRide","M92DirtyRide","M92DirtyWash","M92CleanWash"):
        im=Image.open(out/(n+".png")).convert("RGB")
        assert im.size==(1600,900) and len(im.getcolors(2000000))>100,n
    # Same vehicle, coat, station and camera in dirty and clean captures.
    dirty=Image.open(out/"M92DirtyWash.png").convert("RGB")
    clean=Image.open(out/"M92CleanWash.png").convert("RGB")
    r,g,b=ImageChops.difference(dirty.crop((330,180,1270,650)),clean.crop((330,180,1270,650))).split()
    assert sum(ImageChops.lighter(ImageChops.lighter(r,g),b).histogram()[16:])>2000,"Car-care wash is not visibly effective"
    wash=[Image.open(out/(n+".png")).convert("RGB") for n in ("M93Soap","M93Rinse","M93Clean")]
    assert all(im.size==(1600,900) and len(im.getcolors(2000000))>100 for im in wash)
    r,g,b=ImageChops.difference(wash[0].crop((330,180,1270,650)),wash[2].crop((330,180,1270,650))).split()
    assert sum(ImageChops.lighter(ImageChops.lighter(r,g),b).histogram()[16:])>2000,"Premium soap/clean difference missing"
    ride=[Image.open(out/(n+".png")).convert("RGB") for n in ("M94Day","M94Ramp","M94Night","M94Monster","M94Sports","M94Shine")]
    assert all(im.size==(1600,900) and len(im.getcolors(2000000))>100 for im in ride)
    assert ImageChops.difference(ride[0].crop((0,0,1600,500)),ride[2].crop((0,0,1600,500))).getbbox(),"Night visual missing"
    assert ImageChops.difference(images[1].crop((0,180,1600,550)),images[2].crop((0,180,1600,550))).getbbox()
    for n in ("M94bPedalsIdle","M94bGasPressed","M94bBrakePressed",*(f"M94b-{car}-{phase}" for car in ("police","ambulance","fire") for phase in ("red","blue"))):
        im=Image.open(out/(n+".png")).convert("RGB")
        assert im.size==(1600,900) and len(im.getcolors(2000000))>100,n
    for car in ("police","ambulance","fire"):
        a=Image.open(out/("M94b-"+car+"-red.png")).convert("RGB")
        b=Image.open(out/("M94b-"+car+"-blue.png")).convert("RGB")
        assert ImageChops.difference(a,b).getbbox(),car
    idle=Image.open(out/"M94bPedalsIdle.png").convert("RGB")
    for n,roi in (("M94bGasPressed",(1350,640,1570,890)),("M94bBrakePressed",(1100,640,1340,890))):
        pressed=Image.open(out/(n+".png")).convert("RGB")
        assert ImageChops.difference(idle.crop(roi),pressed.crop(roi)).getbbox(),n
    for n in ("M10Mountain",*(f"M10Transition{k}" for k in range(4))):
        im=Image.open(out/(n+".png")).convert("RGB")
        assert im.size==(1600,900) and len(im.getcolors(2000000))>100,n
    for n in ("M11WheelRotated","M11Ride",*(f"M11Wheel{k}" for k in range(6))):
        im=Image.open(out/(n+".png")).convert("RGB")
        assert im.size==(1600,900) and len(im.getcolors(2000000))>100,n
# Contact bases contain only the lower lever/label; no baked silhouette above y132.
for kind in ("gas","brake"):
    base=Image.open(root/("contact-"+kind+"-base.png")).convert("RGBA")
    assert base.crop((0,0,200,130)).getchannel("A").getbbox() is None,kind
    face=Image.open(root/("contact-"+kind+"-face.png")).convert("RGBA")
    assert face.getchannel("A").getbbox()[3]<=149,kind
for kind in ("turbo","rally","mesh","trail","aero","royal","shine"):
    im=Image.open(root/("wheel-studio-"+kind+".png")).convert("RGBA")
    assert im.getpixel((0,0))[3]==0,kind
for key in ("drive-fx-smoke","drive-fx-beam","drive-fx-glow","drive-fx-droplet","sticker-studio-star","sticker-studio-cloud","sticker-studio-bolt-coral","sticker-studio-rainbow-pastel"):
    im=Image.open(root/(key+".png")).convert("RGBA")
    assert im.getpixel((0,0))[3]==0,key
if len(sys.argv)>1:
    for n in ("M12StickerStudio","M12IdleSmoke","M12ThrottleSmoke","M12MudSplash","M12PotholeSplash","M12NightLamps"):
        im=Image.open(out/(n+".png")).convert("RGB")
        assert im.size==(1600,900) and len(im.getcolors(2000000))>100,n
atlas=Image.open(root/"driver-wardrobe-atlas.png").convert("RGBA")
assert atlas.size==(720,440) and atlas.getpixel((0,0))[3]==0
for row in range(4):
    for col in range(6):
        assert atlas.crop((col*120,row*110,(col+1)*120,(row+1)*110)).getchannel("A").getbbox(),(row,col)
if len(sys.argv)>1:
    for n in ("M13WardrobeDefault","M13Wardrobe1","M13Wardrobe2","M13Wardrobe3","M13WardrobeRide","M14WardrobeMixed"):
        im=Image.open(out/(n+".png")).convert("RGB")
        assert im.size==(1600,900) and len(im.getcolors(2000000))>100,n
for key in ("wash-v2-bubble","wash-v2-jet","wash-v2-drop","wash-v2-shine"):
    im=Image.open(root/(key+".png")).convert("RGBA")
    assert im.getpixel((0,0))[3]==0 and 0<im.getchannel("A").getextrema()[1],key
cells=Image.open(root/"wash-v2-cells.png").convert("RGBA")
assert len(cells.getcolors(16384))>100
if len(sys.argv)>1:
    for n in ("M14Runoff","M14CleanShine"):
        im=Image.open(out/(n+".png")).convert("RGB")
        assert im.size==(1600,900) and len(im.getcolors(2000000))>100,n
standing=Image.open(root/"standing-wardrobe-atlas.png").convert("RGBA")
assert standing.size==(960,960) and standing.getpixel((0,0))[3]==0
for row in range(3):
    for col in range(4):
        assert standing.crop((col*240,row*320,(col+1)*240,(row+1)*320)).getchannel("A").getbbox(),(row,col)
# All garment choices share the same body landmarks (top-down atlas pixels).
# Bounds alone are not aesthetic approval; they prevent registration drift and floor clipping.
for row in range(3):
    for col,region in ((1,(28,138,212,242)),(2,(69,218,171,294)),(3,(60,269,180,312))):
        cell=standing.crop((col*240,row*320,(col+1)*240,(row+1)*320))
        bbox=cell.getchannel("A").point(lambda v:255 if v>64 else 0).getbbox()
        assert bbox and bbox[0]>=region[0] and bbox[1]>=region[1] and bbox[2]<=region[2] and bbox[3]<=region[3],(row,col,bbox)
        if col==1:
            assert cell.getpixel((120,190))[3]>200 and cell.getpixel((120,235))[3]>128,(row,col)
            # Both sleeve ends cover the arm through the cuff; paws remain uncovered.
            assert all(cell.getpixel(pt)[3]>200 for pt in ((50,165),(190,165),(45,184),(195,184))),(row,col)
            assert all(cell.getpixel(pt)[3]<32 for pt in ((35,203),(205,203))),(row,col)
        if col==2:
            assert all(cell.getpixel(pt)[3]>200 for pt in ((91,266),(149,266))),(row,col)
        if col==3:
            assert all(cell.getpixel(pt)[3]>200 for pt in ((91,294),(149,294))),(row,col)
# Unity silently ignores a script with a malformed .meta GUID: fail before native compilation.
import re
for name in ("FleetStandingWardrobe.cs","FleetWardrobeArt.cs","FleetAdventure.cs"):
    meta=Path("Assets/AhzaKids/Runtime")/(name+".meta")
    assert re.search(r"^guid: [0-9a-f]{32}$",meta.read_text(),re.M),meta
print("M9–M14 and standing wardrobe exact-source gates PASS")

# FIELD 0.14.5 additive artwork admission; preserve all previous registered assets.
joy=json.loads(Path("docs/FIELD-0.14.5-assets.json").read_text())
assert len(joy)==43 and len({a["key"] for a in joy})==43
for a in joy:
    p=root/(a["key"]+".png");data=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()==a["sha"],p
    im=Image.open(p).convert("RGBA");assert im.size==(a["width"],a["height"]) and im.getbbox(),p
print("FIELD 0.14.5: 43 additive artwork hashes/dimensions PASS")

# The independent art candidate retains all legacy gates and adds raster validation.
if Path("docs/premium-raster-v1.json").exists():
    import runpy
    runpy.run_path("Tools/check_premium_raster.py", run_name="__main__")

# V9 complete looks: each pose is a complete registered sprite, with transparent cell margins.
for character in ("kitten","musang"):
    im=Image.open(root/"LookV9"/(character+".png")).convert("RGBA")
    assert im.size==(768,1152)
    for row in range(3):
        for col in range(2):
            alpha=im.crop((col*384,row*384,(col+1)*384,(row+1)*384)).getchannel("A")
            bbox=alpha.getbbox()
            assert bbox and bbox[0]>0 and bbox[1]>0 and bbox[2]<384 and bbox[3]<=367,(character,row,col,bbox)
            assert alpha.getextrema()==(0,255) and sum(alpha.histogram()[128:])>14000,(character,row,col)
assert Image.open(root/"LookV9"/"boutique.png").size==(1280,720)
print("V9 complete character looks and boutique asset gates PASS")

# V10 first complete expression pack: exact source and independently registered full sprites.
manifest=json.loads(Path("docs/FIELD-V10-assets.json").read_text())
entry=manifest["assets"][0];p=Path(entry["path"]);data=p.read_bytes()
assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()==entry["sha"]
im=Image.open(p).convert("RGBA");assert im.size==(1152,768)
for row in range(2):
    boxes=[]
    for col in range(3):
        cell=im.crop((col*384,row*384,(col+1)*384,(row+1)*384));alpha=cell.getchannel("A");box=alpha.getbbox()
        assert box and box[0]>0 and box[1]>0 and box[2]<384 and box[3]<=368 and alpha.getextrema()==(0,255),(row,col,box)
        assert sum(alpha.histogram()[128:])>14000,(row,col)
        boxes.append(box)
        if col: assert ImageChops.difference(im.crop((0,row*384,384,(row+1)*384)).convert("RGB"),cell.convert("RGB")).getbbox(),(row,col)
    assert max(b[3] for b in boxes)-min(b[3] for b in boxes)<=2,(row,boxes)
print("V10 registered neutral/blink/smile expression atlas PASS")

# V11 expression masters: exact source art; editor importer removes connected matte and registers frames before GPU compression.
manifest=json.loads(Path("docs/FIELD-V11-assets.json").read_text())
assert len(manifest["assets"])==2
for entry in manifest["assets"]:
    p=Path(entry["path"]);data=p.read_bytes()
    assert hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()==entry["sha"],p
    with Image.open(p) as im:
        assert im.size==(1280,960),p
        rgb=im.convert("RGB")
        for row in range(3):
            neutral=rgb.crop((0,row*320,320,(row+1)*320))
            for col in range(1,4):
                assert ImageChops.difference(neutral,rgb.crop((col*320,row*320,(col+1)*320,(row+1)*320))).getbbox(),(p,row,col)
print("V11 24 exact-source driving expression frames PASS")
