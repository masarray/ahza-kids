using System;
using UnityEngine;
namespace AhzaKids
{
    internal sealed class BrightPlayPaint : IDisposable
    {
        readonly SpriteRenderer body;
        readonly Texture2D texture;
        readonly Sprite sprite;
        readonly GameObject overlay;
        readonly SpriteRenderer renderer;
        readonly Color32[] mask,pixels,foamMaterial;
        public bool HasFoamMaterial=>foamMaterial!=null;
        Color32[] dirtSeed;
        byte[] splatterField; // immutable, continuous organic deposition propensity
        byte[] waterFloor;int mudEvents,snowEvents;
        int dirtSeedCount,dirtSeedAlpha,dirtAlpha,washStartAlpha;
        public bool FinishableDirt=>dirtAlpha>0&&washStartAlpha>0&&dirtAlpha<=Mathf.Max(1,Mathf.RoundToInt(washStartAlpha*.035f));
        float snowFraction;
        public float SnowFraction=>dirtAlpha==0?0:snowFraction;
        public float DirtLoad=>isCoat||maskCount==0?0:dirtAlpha/(255f*maskCount);
        readonly int width,height;
        readonly Sprite originalBody,coatMask;
        readonly Color originalTint;
        readonly bool isCoat;
        readonly int maskCount;
        Color coatFrom,coatTo;
        Color32 target;
        float coatTime,coatDuration;
        bool dirty;
        public bool CoatSettled=>!isCoat||coatTime>=coatDuration;
        public int Capacity=>maskCount;
        public Color32 Target=>target;
        public int Count {get;private set;}
        public BrightPlayPaint(SpriteRenderer body,Sprite source,int sortOffset=1,BrightPlayPaint sharedMask=null,Color32[] foamCells=null,bool overlayOnly=false,Sprite[] coverage=null)
        {
            this.body=body;foamMaterial=foamCells!=null&&foamCells.Length==128*128?foamCells:null;originalBody=body.sprite;originalTint=body.color;coatMask=source;isCoat=sharedMask==null&&!overlayOnly;
            width=(int)body.sprite.rect.width;height=(int)body.sprite.rect.height;
            if(source.rect.size!=body.sprite.rect.size||(source.pivot-body.sprite.pivot).sqrMagnitude>.01f)throw new InvalidOperationException("Mask registration");
            if(sharedMask!=null)mask=sharedMask.mask;
            else {
            var rt=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var previous=RenderTexture.active;Texture2D read=null;
            try{
                Graphics.Blit(source.texture,rt);RenderTexture.active=rt;
                read=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
                read.ReadPixels(new Rect(0,0,width,height),0,0);read.Apply(false,false);mask=read.GetPixels32();
                if(coverage!=null)foreach(var layer in coverage){
                    if(!layer)continue;
                    if(layer.rect.size!=source.rect.size||layer.pivot!=source.pivot)throw new InvalidOperationException("Surface registration");
                    Graphics.Blit(layer.texture,rt);RenderTexture.active=rt;read.ReadPixels(new Rect(0,0,width,height),0,0);read.Apply(false,false);
                    var part=read.GetPixels32();for(int i=0;i<mask.Length;i++)if(part[i].a>mask[i].a)mask[i].a=part[i].a;
                }
            }finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);Release(read);}
            }
            foreach(var px in mask)if(px.a>=128)maskCount++;
            // The body and white mask have identical registered geometry. A single tint is the canonical coat;
            // do not accumulate overlapping colored brush stamps or double-blend the silhouette edge.
            if(isCoat)return;
            pixels=new Color32[width*height];
            texture=new Texture2D(width,height,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            texture.SetPixels32(pixels);texture.Apply(false,false);
            sprite=Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(body.sprite.pivot.x/width,body.sprite.pivot.y/height),body.sprite.pixelsPerUnit,0,SpriteMeshType.FullRect);
            overlay=new GameObject("Runtime_Paint");overlay.transform.SetParent(body.transform,false);
            renderer=overlay.AddComponent<SpriteRenderer>();renderer.sprite=sprite;if(!overlayOnly)renderer.sharedMaterial=body.sharedMaterial;renderer.sortingLayerID=body.sortingLayerID;renderer.sortingOrder=body.sortingOrder+sortOffset;
        }
        Vector2 Pixel(Vector3 world){var p=body.transform.InverseTransformPoint(world);return new Vector2(p.x,p.y)*body.sprite.pixelsPerUnit+body.sprite.pivot;}
        public Vector3 WorldPixel(int x,int y)=>body.transform.TransformPoint(new Vector3((x+.5f-body.sprite.pivot.x)/body.sprite.pixelsPerUnit,(y+.5f-body.sprite.pivot.y)/body.sprite.pixelsPerUnit,0));
        public bool Contains(Vector3 world){var p=Pixel(world);int x=Mathf.FloorToInt(p.x),y=Mathf.FloorToInt(p.y);return x>=0&&x<width&&y>=0&&y<height&&mask[y*width+x].a>=128;}
        public bool Stroke(Vector3 from,Vector3 to,Color32 c,int tool)
        {
            return Contains(to)&&ApplyCoat(c,tool);
        }
        public bool ApplyCoat(Color32 c,int tool)
        {
            if(!isCoat||(Count>0&&target.Equals(c)))return false;
            coatFrom=Count==0?(Color)new Color32(8,184,248,255):body.color;
            coatTo=c;target=c;coatTime=0;
            coatDuration=tool==0?.38f:tool==1?.28f:.48f;
            body.sprite=coatMask;body.color=coatFrom;Count=maskCount;
            return true;
        }
        public bool AdvanceCoat(float dt)
        {
            if(!isCoat||CoatSettled||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return false;
            coatTime=Mathf.Min(coatDuration,coatTime+Mathf.Min(.1f,dt));
            float t=coatTime/coatDuration;t=t*t*(3-2*t);
            body.color=Color.Lerp(coatFrom,coatTo,t);
            return CoatSettled;
        }
        public void SetVisible(bool value){if(renderer)renderer.enabled=value;}
        byte[] PrepareSplatterField()
        {
            var field=new byte[width*height];
            uint rng=0x73a52c91u;
            float Next(){rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;return (rng&0x00ffffffu)/16777216f;}
            // Multi-scale splats: a few broad patches, many drops and tiny flecks.
            // No repeated grid or axis-aligned activation boundaries.
            for(int k=0;k<310;k++){
                float cx=Next()*width,cy=Next()*height,scale=k<32?.070f:k<130?.028f:.008f;
                float radius=width*scale*Mathf.Lerp(.45f,1.45f,Next());
                float rx=Mathf.Max(2,radius),ry=rx*Mathf.Lerp(.48f,1.06f,Next());
                float strength=Mathf.Lerp(.48f,1f,Next()),angle=Next()*6.2831853f;
                float cs=Mathf.Cos(angle),sn=Mathf.Sin(angle),phase=Next()*6.2831853f;
                int extent=Mathf.CeilToInt(Mathf.Max(rx,ry)*1.25f);
                int x0=Mathf.Max(0,(int)cx-extent),x1=Mathf.Min(width-1,(int)cx+extent);
                int y0=Mathf.Max(0,(int)cy-extent),y1=Mathf.Min(height-1,(int)cy+extent);
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    int i=y*width+x;if(mask[i].a<128)continue;
                    float px=x+.5f-cx,py=y+.5f-cy;
                    float dx=(px*cs+py*sn)/rx,dy=(-px*sn+py*cs)/ry;
                    float d=dx*dx+dy*dy;if(d>1.38f)continue;
                    float boundary=1-d+.18f*Mathf.Sin(dx*7+dy*5+phase)+.11f*Mathf.Cos(dy*11-dx*4+phase);
                    float stamp=strength*Mathf.Clamp01(boundary*3.4f);
                    // Overlapping droplets accumulate instead of forming a tiled texture.
                    field[i]=(byte)Mathf.RoundToInt(255f-(255f-field[i])*(1-stamp));
                }
            }
            return field;
        }
        // Prepare once at the station transition, not at the first moving-frame mud contact.
        public void PrepareDirt(float maxYFraction=1f,bool roadWear=false)
        {
            if(isCoat||dirtSeed!=null)return;
            dirtSeed=new Color32[width*height];dirtSeedCount=0;
            if(roadWear)splatterField=PrepareSplatterField();
            var cx=new float[7];var cy=new float[7];var invX=new float[7];var invY=new float[7];
            for(int k=0;k<7;k++){cx[k]=.08f+k*.14f;cy[k]=.36f+.18f*Mathf.Sin(k*2.4f);
                invX[k]=1/(.09f+.018f*Mathf.Sin(k));invY[k]=1/(.28f+.04f*Mathf.Cos(k));}
            for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                int i=y*width+x;byte ma=mask[i].a;if(ma<128)continue;
                float u=x/(float)width,v=y/(float)height,p=0;if(v>maxYFraction)continue;
                if(roadWear){
                    float patch=splatterField[i]/255f;
                    float texture=Mathf.PerlinNoise(u*15.7f+3.1f,v*11.9f+6.3f);
                    uint fine=unchecked((uint)(x*197891+y*83492791));fine=unchecked((fine^(fine>>13))*1274126177u);
                    float grain=(fine&255)/255f;
                    float material=.48f*texture+.20f*grain+.32f*patch;
                    byte a=(byte)Mathf.Min(ma,Mathf.RoundToInt(255*(.90f+.08f*patch+.02f*texture)));
                    dirtSeed[i]=new Color32((byte)(70+62*material),(byte)(39+41*material),(byte)(22+30*material),a);
                    dirtSeedCount++;dirtSeedAlpha+=a;continue;
                }
                for(int k=0;k<7;k++){
                    float dx=(u-cx[k])*invX[k],dy=(v-cy[k])*invY[k],r=dx*dx+dy*dy;
                    // Even the maximum edge perturbation cannot reach this pixel.
                    if(r>=1.22f)continue;
                    float edge=1-r+.13f*Mathf.Sin(dx*6+dy*5)+.09f*Mathf.Cos(dy*9-dx*3);
                    p=Mathf.Max(p,Mathf.Clamp01(edge*4));
                }
                // Fleet road wear: a dusty veil over the body, stronger irregular splashes near the wheels.
                float dust=roadWear?(.25f+.055f*Mathf.Sin(u*18+v*11)+.035f*Mathf.Cos(u*49-v*31))*255:0;
                byte alpha=(byte)Mathf.Min(ma,Mathf.RoundToInt(Mathf.Max(dust,p*226)));if(alpha==0)continue;
                float shade=.5f+.5f*Mathf.Sin(u*28+v*19);
                dirtSeed[i]=new Color32((byte)(140+24*shade),(byte)(85+18*shade),(byte)(48+10*shade),alpha);dirtSeedCount++;dirtSeedAlpha+=alpha;
            }
        }
        public void SeedDirt()
        {
            if(isCoat)return;
            PrepareDirt();Array.Copy(dirtSeed,pixels,pixels.Length);Count=dirtSeedCount;dirtAlpha=dirtSeedAlpha;dirty=true;Flush();
        }
        // Local deposition: a bounded dose per real axle contact or elapsed snowfall pulse.
        // No distance-based blanket, no global opacity/color rewrite when weather changes.
        public bool AccumulateRoadDirt(bool splash,float snow=0,float origin=.5f,float strength=1f)
        {
            if(isCoat||dirtSeed==null)return false;
            bool falling=snow>.5f;
            float dose=Mathf.Clamp01(strength);
            if(dose<=0)return false;
            int events=falling?++snowEvents:++mudEvents;
            float advance=.25f+.61f*Mathf.Clamp01((events-1)/30f);
            int maxIncrement=falling?10:splash?16:9;
            bool changed=false;
            int oldTotal=dirtAlpha;
            for(int i=0;i<pixels.Length;i++){
                var seed=dirtSeed[i];if(seed.a==0)continue;
                float vertical=(i/width+.5f)/height,u=(i%width+.5f)/width;
                float patch=splatterField==null?1f:splatterField[i]/255f;
                float direction=falling?1-vertical:vertical;
                float threshold=.68f*direction+.32f*(1-patch);
                float coverage=Mathf.Clamp01((advance-threshold)*5f);
                if(coverage<=0)continue;
                // Splash starts near the actual axle and low panels, snowfall arrives from above.
                float locality=falling?1f:Mathf.Lerp(.22f,1f,1-Mathf.Clamp01(Mathf.Abs(u-origin)/.55f));
                float amount=maxIncrement*dose*coverage*locality*Mathf.Lerp(.45f,1f,patch);
                int increment=Mathf.RoundToInt(amount);if(increment<=0)continue;
                var old=pixels[i];
                byte alpha=(byte)Mathf.Min(seed.a,old.a+increment);
                var tint=falling?new Color32((byte)(224+seed.r/8),(byte)(234+seed.g/8),252,255):seed;
                if(old.a>0){
                    float blend=Mathf.Max((alpha-old.a)/(float)alpha,increment/(float)seed.a);
                    tint=Color32.Lerp(old,tint,blend);
                }
                tint.a=alpha;
                if(tint.Equals(old))continue;
                if(old.a==0)Count++;
                dirtAlpha+=alpha-old.a;pixels[i]=tint;changed=true;
            }
            if(changed){
                // Wheel tint tracks the accumulated climate gradually; body tint is per-pixel.
                snowFraction=oldTotal==0?(falling?1f:0f):Mathf.MoveTowards(snowFraction,falling?1f:0f,(falling?.04f:.022f)*dose);
                waterFloor=null;dirty=true;
            }
            return changed;
        }
        public bool DepositAt(Vector3 point,bool splash,float strength)
        {
            float origin=Mathf.Clamp01(Pixel(point).x/width);
            return AccumulateRoadDirt(splash,0f,origin,strength);
        }
        // Soap action belongs to the dirt surface, not the lifetime of its visual bubbles.
        // Record it during the existing bounded brush pass, including partially transparent edges.
        public bool FoamStroke(Vector3 from,Vector3 to,BrightPlayPaint dirtToLather=null)
        {
            if(dirtToLather!=null){
                if(dirtToLather.width!=width||dirtToLather.height!=height||dirtToLather.body!=body)
                    throw new InvalidOperationException("Soap/dirt registration");
                dirtToLather.BeginWash();
            }
            return Brush(from,to,48,true,null,dirtToLather);
        }
        // The machine touches registered columns instead of generating thousands of
        // synthetic sponge strokes. Each surface retains its own canonical mask.
        internal bool AutomaticBand(float fromX,float toX,bool lather,BrightPlayPaint dirt=null)
        {
            if(isCoat)return false;
            if(dirt!=null&&(dirt.width!=width||dirt.height!=height||dirt.body!=body))
                throw new InvalidOperationException("Automatic wash registration");
            if(lather&&dirt!=null)dirt.BeginWash();
            float a=Pixel(new Vector3(fromX,0,0)).x,b=Pixel(new Vector3(toX,0,0)).x;
            int x0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a,b)),0,width),x1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a,b)),0,width);
            if(x0>=x1)return false;
            bool changed=false;
            for(int y=0;y<height;y++)for(int x=x0;x<x1;x++){
                int i=y*width+x;var before=pixels[i];var next=before;
                if(lather){
                    if(mask[i].a<128)continue;
                    var cell=foamMaterial!=null?foamMaterial[(y&127)*128+(x&127)]:new Color32(239,253,255,255);
                    int alpha=Mathf.Min(mask[i].a,Mathf.RoundToInt(Mathf.Lerp(170,230,cell.a/255f)));
                    if(before.a<alpha){next=cell;next.a=(byte)alpha;}
                    if(dirt!=null)dirt.waterFloor[i]=0;
                }else{if(before.a==0)continue;next.a=0;if(waterFloor!=null)waterFloor[i]=0;}
                if(next.Equals(before))continue;
                if(before.a==0&&next.a>0)Count++;
                if(before.a>0&&next.a==0)Count--;
                dirtAlpha+=next.a-before.a;pixels[i]=next;changed=true;
            }
            if(changed)dirty=true;
            return changed;
        }
        public bool Scrub(Vector3 from,Vector3 to)=>Brush(from,to,48,false);
        public bool Rinse(Vector3 from,Vector3 to)=>Brush(from,to,64,false);
        public void BeginWash(){if(pixels==null||waterFloor!=null)return;washStartAlpha=dirtAlpha;waterFloor=new byte[pixels.Length];for(int i=0;i<pixels.Length;i++)waterFloor[i]=(byte)Mathf.CeilToInt(pixels[i].a*.56f);}
        public bool RinseDirt(Vector3 from,Vector3 to,BrightPlayPaint soap){if(waterFloor==null)BeginWash();return Brush(from,to,64,false,soap);}
        bool Brush(Vector3 from,Vector3 to,int radius,bool foam,BrightPlayPaint soap=null,BrightPlayPaint dirtToLather=null)
        {
            if(isCoat)return false;
            var a=Pixel(from);var b=Pixel(to);
            a.x=Mathf.Clamp(a.x,-60,width+60);a.y=Mathf.Clamp(a.y,-60,height+60);
            b.x=Mathf.Clamp(b.x,-60,width+60);b.y=Mathf.Clamp(b.y,-60,height+60);
            int steps=Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(a,b)/18),foam?0:1,128);
            bool changed=false;
            for(int j=0;j<=steps;j++){
                Vector2 p=Vector2.Lerp(a,b,steps==0?0:j/(float)steps);
                int x0=Mathf.Max(0,Mathf.FloorToInt(p.x-radius)),x1=Mathf.Min(width-1,Mathf.CeilToInt(p.x+radius));
                int y0=Mathf.Max(0,Mathf.FloorToInt(p.y-radius)),y1=Mathf.Min(height-1,Mathf.CeilToInt(p.y+radius));
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    int idx=y*width+x;var c=pixels[idx];if(foam?mask[idx].a<128:c.a==0)continue;
                    float dx=x+.5f-p.x,dy=y+.5f-p.y,d2=dx*dx+dy*dy;if(d2>=radius*radius)continue;
                    byte alpha;
                    if(foam){
                        if(c.a>=230){if(dirtToLather!=null)dirtToLather.waterFloor[idx]=0;continue;}
                        float edge=Mathf.Clamp01((radius-Mathf.Sqrt(d2))/8);
                        float variation=foamMaterial!=null?Mathf.Lerp(.68f,1f,foamMaterial[(y&127)*128+(x&127)].a/255f):.78f+.13f*Mathf.Sin(x*.19f+y*.13f)+.07f*Mathf.Cos(x*.31f-y*.22f);
                        alpha=(byte)Mathf.Max(c.a,Mathf.Min(mask[idx].a,Mathf.RoundToInt(230*variation*edge)));
                        if(alpha>0&&dirtToLather!=null)dirtToLather.waterFloor[idx]=0;
                    }else if(soap!=null){bool lather=waterFloor[idx]==0||soap.pixels[idx].a>0;int floor=lather?0:Mathf.Min(c.a,waterFloor[idx]);float edge=Mathf.Clamp01((radius-Mathf.Sqrt(d2))/6);alpha=(byte)Mathf.Max(floor,lather?Mathf.FloorToInt(c.a*(1-edge)):Mathf.FloorToInt(c.a-edge*Mathf.Max(1,c.a*.22f)));if(lather)waterFloor[idx]=0;}else alpha=(byte)Mathf.FloorToInt(c.a*Mathf.Clamp01((Mathf.Sqrt(d2)-radius+6)/6));
                    if(alpha==c.a)continue;if(c.a==0)Count++;if(alpha==0)Count--;dirtAlpha+=alpha-c.a;
                    if(foam){c=foamMaterial!=null?foamMaterial[(y&127)*128+(x&127)]:new Color32(239,253,255,255);c.a=alpha;}else c.a=alpha;
                    pixels[idx]=c;changed=true;
                }
            }
            dirty|=changed;return changed;
        }
        public bool Integrity(){if(isCoat)return Count==0?body.sprite==originalBody:Count==maskCount&&body.sprite==coatMask;for(int i=0;i<pixels.Length;i++)if(pixels[i].a>mask[i].a||(mask[i].a<128&&pixels[i].a!=0))return false;return true;}
        public void Flush(){if(!dirty)return;texture.SetPixels32(pixels);texture.Apply(false,false);dirty=false;}
        public void Clear(){if(isCoat){body.sprite=originalBody;body.color=originalTint;Count=0;coatTime=coatDuration=0;target=default;return;}Array.Clear(pixels,0,pixels.Length);waterFloor=null;Count=0;dirtAlpha=0;washStartAlpha=0;mudEvents=snowEvents=0;snowFraction=0;dirty=true;Flush();}
        public void Dispose(){Release(overlay);Release(sprite);Release(texture);}
        internal static void Release(UnityEngine.Object o){if(!o)return;if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);}
    }
}
