"""M4.1 offline asset admission. Native Unity qualification is separate."""
import argparse
import json
import math
import re
from pathlib import Path
from PIL import Image, ImageChops, ImageStat

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets/AhzaKids/M4_1"
OUT = ROOT / "Qualification/out"
REF = ROOT / "Qualification/FigmaRest.png"

def check(condition, message):
    if not condition:
        raise AssertionError(message)

def parity(actual, ref, label):
    diff = ImageChops.difference(actual.convert("RGB"), ref.convert("RGB"))
    mean = sum(ImageStat.Stat(diff).mean) / 3
    # Fraction of pixels with an error greater than 24 in at least one RGB channel.
    worst = ImageChops.lighter(ImageChops.lighter(*diff.split()[:2]), diff.split()[2])
    fraction = sum(worst.histogram()[25:]) / (ref.width * ref.height)
    print(f"{label}: MAE={mean:.4f}, pixels>24={fraction:.3%}")
    diff.save(OUT / (label + "-diff.png"))
    check(mean <= 3.0 and fraction <= 0.04, label + " parity threshold exceeded")
    return {"mae": mean, "fraction_gt_24": fraction}

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--native", type=Path, help="actual Unity capture to compare in addition to offline proof")
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    m = json.loads((ASSETS / "manifest.json").read_text())
    check((m["schema"],m["width"],m["height"],m["ppu"]) == (1,1600,900,100), "contract")
    check(tuple(map(len,(m["assets"],m["joints"],m["sockets"],m["sprites"]))) == (47,11,9,35), "counts")
    assets = {}
    guids = {}
    for a in m["assets"]:
        key=a["key"]
        check(key not in assets and a["filename"]==key.replace("/","__")+".png","asset key")
        p=ASSETS / "Sprites" / a["filename"]
        im=Image.open(p); im.load()
        check(im.mode=="RGBA" and list(im.size)==a["size"],key+" dimensions or mode")
        alpha=im.getchannel("A")
        check(alpha.getbbox() is not None,key+" empty")
        w,h=im.size
        bbox=alpha.getbbox()
        check(bbox[0]>=1 and bbox[1]>=1 and bbox[2]<=w-1 and bbox[3]<=h-1,key+" insufficient transparent border")
        check(all(math.isfinite(x) and 0<=x<=1 for x in a["pivot"]),key+" pivot")
        meta=p.with_suffix(".png.meta").read_text()
        guid=re.search(r"^guid: ([a-f0-9]{32})$",meta,re.M).group(1)
        check(guid not in guids.values(), "duplicate GUID")
        guids[key]=guid
        piv=re.search(r"spritePivot: \{x: ([^,]+), y: ([^}]+)\}",meta)
        check(all(abs(float(x)-y)<1e-7 for x,y in zip(piv.groups(),a["pivot"])),key+" meta pivot")
        check("spritePixelsToUnits: 100" in meta and "spriteMode: 1" in meta and "alignment: 9" in meta,key+" import settings")
        assets[key]=(a,im)
    check(len(list((ASSETS/"Sprites").glob("*.png")))==47,"unexpected PNG count")
    check(assets["vehicle/body"][0]["size"]==assets["vehicle/paint-mask"][0]["size"],"mask dimensions")
    check(assets["vehicle/body"][0]["pivot"]==assets["vehicle/paint-mask"][0]["pivot"],"mask pivot")
    check(assets["vehicle/body"][0]["origin"]==assets["vehicle/paint-mask"][0]["origin"],"mask registration")
    pos={"": [800.,450.]}
    def project(parent, local):
        return [parent[0]+100*local[0],parent[1]-100*local[1]]
    for j in m["joints"]:
        check(j["parent"] in pos and j["name"] not in pos,"joint hierarchy")
        pos[j["name"]]=project(pos[j["parent"]],j["localUnity"])
    sockets=set()
    for s in m["sockets"]:
        check(s["parent"] in pos and s["name"] not in sockets,"socket hierarchy")
        sockets.add(s["name"])
    canvas=Image.new("RGBA",(1600,900))
    layers=sorted(m["sprites"],key=lambda l:l["order"])
    check([l["order"] for l in layers]==list(range(35)),"sort order")
    prefab=(ASSETS/"BrightPlayGarage.prefab").read_text()
    check(len(re.findall(r"^--- !u!1 &",prefab,re.M))==56,"prefab object count")
    check(len(re.findall(r"^--- !u!212 &",prefab,re.M))==35,"prefab renderers")
    for l in layers:
        a,im=assets[l["key"]]
        anchor=project(pos[l["joint"]],l["localUnity"])
        ox=anchor[0]-a["size"][0]*a["pivot"][0]
        oy=anchor[1]-a["size"][1]*(1-a["pivot"][1])
        check(max(abs(ox-l["origin"][0]),abs(oy-l["origin"][1]))<.01,l["key"]+" registration")
        check(f"m_Sprite: {{fileID: 21300000, guid: {guids[l['key']]}, type: 3}}" in prefab,l["key"]+" missing sprite binding")
        canvas.alpha_composite(im,(round(ox),round(oy)))
    ref=Image.open(REF)
    check(ref.size==canvas.size,"reference dimensions")
    canvas.save(OUT/"OfflineRest.png")
    report={"sprites":47,"registered_layers":35,"joints":11,"sockets":9,"offline":parity(canvas,ref,"offline")}
    if args.native:
        native=Image.open(args.native)
        check(native.size==ref.size,"native dimensions")
        report["native"]=parity(native,ref,"native")
    (OUT/"report.json").write_text(json.dumps(report,indent=2)+"\n")
    print("M4.1 OFFLINE PASS (native qualification separate)")
if __name__=="__main__":
    main()
