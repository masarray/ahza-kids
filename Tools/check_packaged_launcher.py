"""Inspect the actual compiled adaptive-icon XML and its packaged density resources.
No dependency on AAPT obfuscated filenames or XML textual dump formats.
"""
import io
import struct
from PIL import Image

def u16(b,o): return struct.unpack_from("<H",b,o)[0]
def u32(b,o): return struct.unpack_from("<I",b,o)[0]

def chunks(b,start,end):
    while start<end:
        kind,header,size=struct.unpack_from("<HHI",b,start)
        assert 8<=header<=size and start+size<=end,"Invalid Android resource chunk"
        yield start,kind,header,size
        start+=size

def string_pool(b,p):
    header=u16(b,p+2)
    count=u32(b,p+8)
    utf8=bool(u32(b,p+16)&256)
    strings=u32(b,p+20)
    def read(idx):
        assert 0<=idx<count,"Invalid resource string index"
        o=p+strings+u32(b,p+header+4*idx)
        if utf8:
            def length(pos):
                return (((b[pos]&127)<<8)|b[pos+1],pos+2) if b[pos]&128 else (b[pos],pos+1)
            _,o=length(o)
            n,o=length(o)
            return b[o:o+n].decode("utf-8")
        n=u16(b,o);o+=2
        if n&0x8000:
            n=((n&0x7fff)<<16)|u16(b,o);o+=2
        return b[o:o+2*n].decode("utf-16le")
    return read

def layer_refs(b):
    names=None;refs={}
    for p,kind,header,size in chunks(b,u16(b,2),len(b)):
        if kind==1: names=string_pool(b,p)
        if kind!=0x102: continue
        assert names is not None
        ext=p+16
        tag=names(u32(b,ext+4))
        if tag not in ("foreground","background"): continue
        start,step,count=struct.unpack_from("<HHH",b,ext+8)
        for i in range(count):
            at=ext+start+i*step
            if names(u32(b,at+4))=="drawable":
                assert b[at+15]==1,"Adaptive drawable must reference a resource"
                refs[tag]=u32(b,at+16)
    assert set(refs)=={"foreground","background"} and refs["foreground"]!=refs["background"],"Missing/distinct adaptive layers"
    return refs

def resource_files(b,rid):
    global_strings=None;out={}
    for p,kind,header,size in chunks(b,u16(b,2),len(b)):
        if kind==1: global_strings=string_pool(b,p)
        if kind!=0x200 or u32(b,p+8)!=(rid>>24): continue
        offset=u32(b,p+284) if header>=288 else 0
        for q,t,h,s in chunks(b,p+header,p+size):
            if t!=0x201 or b[q+8]+offset!=((rid>>16)&255): continue
            idx=rid&65535;count=u32(b,q+12);flags=b[q+9]
            if flags&1:
                entries={u16(b,q+h+4*i):u16(b,q+h+4*i+2)*4 for i in range(count)}
                entry=entries.get(idx)
                if entry is None: continue
            elif idx>=count: continue
            elif flags&2:
                v=u16(b,q+h+2*idx)
                if v==65535: continue
                entry=v*4
            else:
                entry=u32(b,q+h+4*idx)
                if entry==0xffffffff: continue
            at=q+u32(b,q+16)+entry
            assert not (u16(b,at+2)&1),"Unexpected complex icon resource"
            value=at+u16(b,at)
            assert b[value+3]==3,"Adaptive icon layer must be a packaged file"
            density=u16(b,q+34)
            out[density]=global_strings(u32(b,value+4))
    return out

def verify_launcher(z,icons):
    report={}
    expected={120:81,160:108,240:162,320:216,480:324,640:432}
    table=z.read("resources.arsc")
    xmls=sorted(set(p for p in icons if p.endswith(".xml")))
    assert xmls,"Expected an adaptive launcher icon on Android 8+"
    for path in xmls:
        refs=layer_refs(z.read(path));layers={}
        for role,rid in refs.items():
            files=resource_files(table,rid)
            assert set(expected)<=set(files),(role,"Missing density",files)
            evidence=[]
            for density,pixels in expected.items():
                resource=files[density]
                with Image.open(io.BytesIO(z.read(resource))) as raw:
                    im=raw.convert("RGBA")
                assert im.size==(pixels,pixels),(role,density,im.size)
                alpha=im.getchannel("A")
                corners=[alpha.getpixel(pt) for pt in [(0,0),(pixels-1,0),(0,pixels-1),(pixels-1,pixels-1)]]
                center=alpha.getpixel((pixels//2,pixels//2))
                if role=="foreground":
                    assert max(corners)<=16 and center>=240,(role,density,resource,"Opaque background wrongly covers foreground",corners,center)
                else:
                    assert alpha.getextrema()==(255,255),(role,density,resource,"Background must be opaque")
                evidence.append({"density":density,"resource":resource,"size":pixels,"corners":corners,"center":center})
            layers[role]=evidence
        report[path]=layers
    return report
