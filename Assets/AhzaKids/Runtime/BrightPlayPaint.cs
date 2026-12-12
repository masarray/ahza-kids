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
        readonly Color32[] mask,pixels;
        readonly int width,height;
        bool dirty;
        public int Count {get;private set;}
        public BrightPlayPaint(SpriteRenderer body,Sprite source,int sortOffset=1,BrightPlayPaint sharedMask=null)
        {
            this.body=body;width=(int)body.sprite.rect.width;height=(int)body.sprite.rect.height;
            if(source.rect.size!=body.sprite.rect.size||(source.pivot-body.sprite.pivot).sqrMagnitude>.01f)throw new InvalidOperationException("Mask registration");
            if(sharedMask!=null)mask=sharedMask.mask;
            else {
            var rt=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var previous=RenderTexture.active;Texture2D read=null;
            try{
                Graphics.Blit(source.texture,rt);RenderTexture.active=rt;
                read=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
                read.ReadPixels(new Rect(0,0,width,height),0,0);read.Apply(false,false);mask=read.GetPixels32();
            }finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);Release(read);}
            }
            pixels=new Color32[width*height];
            texture=new Texture2D(width,height,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            texture.SetPixels32(pixels);texture.Apply(false,false);
            sprite=Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(body.sprite.pivot.x/width,body.sprite.pivot.y/height),body.sprite.pixelsPerUnit,0,SpriteMeshType.FullRect);
            overlay=new GameObject("Runtime_Paint");overlay.transform.SetParent(body.transform,false);
            renderer=overlay.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sharedMaterial=body.sharedMaterial;renderer.sortingLayerID=body.sortingLayerID;renderer.sortingOrder=body.sortingOrder+sortOffset;
        }
        Vector2 Pixel(Vector3 world){var p=body.transform.InverseTransformPoint(world);return new Vector2(p.x,p.y)*body.sprite.pixelsPerUnit+body.sprite.pivot;}
        public Vector3 WorldPixel(int x,int y)=>body.transform.TransformPoint(new Vector3((x+.5f-body.sprite.pivot.x)/body.sprite.pixelsPerUnit,(y+.5f-body.sprite.pivot.y)/body.sprite.pixelsPerUnit,0));
        public bool Contains(Vector3 world){var p=Pixel(world);int x=Mathf.FloorToInt(p.x),y=Mathf.FloorToInt(p.y);return x>=0&&x<width&&y>=0&&y<height&&mask[y*width+x].a>=128;}
        public bool Stroke(Vector3 from,Vector3 to,Color32 c,int tool)
        {
            if(!Contains(to))return false;if(!Contains(from))from=to;
            var a=Pixel(from);var b=Pixel(to);int radius=tool==1?34:tool==2?40:18;
            int steps=Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(a,b)/(radius*.45f)),1,128);bool changed=false;
            for(int i=0;i<=steps;i++)changed|=Stamp(Vector2.Lerp(a,b,i/(float)steps),c,radius,tool==2);
            dirty|=changed;return changed;
        }
        bool Stamp(Vector2 p,Color32 c,int radius,bool spray)
        {
            int x0=Mathf.Max(0,Mathf.FloorToInt(p.x-radius)),x1=Mathf.Min(width-1,Mathf.CeilToInt(p.x+radius));
            int y0=Mathf.Max(0,Mathf.FloorToInt(p.y-radius)),y1=Mathf.Min(height-1,Mathf.CeilToInt(p.y+radius));bool changed=false;
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                int idx=y*width+x;byte ma=mask[idx].a;if(ma<128)continue;
                float dx=x+.5f-p.x,dy=y+.5f-p.y,d2=dx*dx+dy*dy;if(d2>=radius*radius)continue;
                float coverage=Mathf.Clamp01((radius-Mathf.Sqrt(d2))/2);
                if(spray){uint hash=unchecked((uint)(x*73856093^y*19349663^(int)p.x*83492791^(int)p.y));hash^=hash>>13;coverage*=((hash&255)<115)?(.35f+.45f*(1-d2/(radius*radius))):0;}
                float sa=coverage*ma/255f;if(sa<=0)continue;
                var prev=pixels[idx];float da=prev.a/255f,oa=sa+da*(1-sa);
                var next=new Color32((byte)Mathf.RoundToInt((c.r*sa+prev.r*da*(1-sa))/oa),(byte)Mathf.RoundToInt((c.g*sa+prev.g*da*(1-sa))/oa),(byte)Mathf.RoundToInt((c.b*sa+prev.b*da*(1-sa))/oa),(byte)Mathf.Min(ma,Mathf.RoundToInt(oa*255)));
                if(next.Equals(prev))continue;if(prev.a==0&&next.a>0)Count++;pixels[idx]=next;changed=true;
            }return changed;
        }
        public void SetVisible(bool value){if(renderer)renderer.enabled=value;}
        public void SeedDirt()
        {
            Array.Clear(pixels,0,pixels.Length);Count=0;
            // Organic deterministic patches confined to registered body mask; no source texture changes.
            for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                int i=y*width+x;byte ma=mask[i].a;if(ma<128)continue;
                float u=x/(float)width,v=y/(float)height;
                float p=0;
                for(int k=0;k<7;k++){
                    float cx=.08f+k*.14f,cy=.36f+.18f*Mathf.Sin(k*2.4f);
                    float dx=(u-cx)/(.09f+.018f*Mathf.Sin(k)),dy=(v-cy)/(.28f+.04f*Mathf.Cos(k));
                    float edge=1-dx*dx-dy*dy+.13f*Mathf.Sin(dx*6+dy*5)+.09f*Mathf.Cos(dy*9-dx*3);
                    p=Mathf.Max(p,Mathf.Clamp01(edge*4));
                }
                byte alpha=(byte)Mathf.Min(ma,Mathf.RoundToInt(p*226));if(alpha==0)continue;
                float shade=.5f+.5f*Mathf.Sin(u*28+v*19);
                pixels[i]=new Color32((byte)(140+24*shade),(byte)(85+18*shade),(byte)(48+10*shade),alpha);Count++;
            }
            dirty=true;Flush();
        }
        public bool Scrub(Vector3 from,Vector3 to)
        {
            var a=Pixel(from);var b=Pixel(to);
            a.x=Mathf.Clamp(a.x,-60,width+60);a.y=Mathf.Clamp(a.y,-60,height+60);
            b.x=Mathf.Clamp(b.x,-60,width+60);b.y=Mathf.Clamp(b.y,-60,height+60);
            const int radius=48;
            int steps=Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(a,b)/18),1,128);
            bool changed=false;
            for(int j=0;j<=steps;j++){
                Vector2 p=Vector2.Lerp(a,b,j/(float)steps);
                int x0=Mathf.Max(0,Mathf.FloorToInt(p.x-radius)),x1=Mathf.Min(width-1,Mathf.CeilToInt(p.x+radius));
                int y0=Mathf.Max(0,Mathf.FloorToInt(p.y-radius)),y1=Mathf.Min(height-1,Mathf.CeilToInt(p.y+radius));
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    int idx=y*width+x;var c=pixels[idx];if(c.a==0)continue;
                    float dx=x+.5f-p.x,dy=y+.5f-p.y,d2=dx*dx+dy*dy;if(d2>=radius*radius)continue;
                    byte alpha=(byte)Mathf.FloorToInt(c.a*Mathf.Clamp01((Mathf.Sqrt(d2)-radius+6)/6));
                    if(alpha==c.a)continue;if(alpha==0)Count--;c.a=alpha;pixels[idx]=c;changed=true;
                }
            }
            dirty|=changed;return changed;
        }
        public bool Integrity(){for(int i=0;i<pixels.Length;i++)if(pixels[i].a>mask[i].a||(mask[i].a<128&&pixels[i].a!=0))return false;return true;}
        public void Flush(){if(!dirty)return;texture.SetPixels32(pixels);texture.Apply(false,false);dirty=false;}
        public void Clear(){Array.Clear(pixels,0,pixels.Length);Count=0;dirty=true;Flush();}
        public void Dispose(){Release(overlay);Release(sprite);Release(texture);}
        internal static void Release(UnityEngine.Object o){if(!o)return;if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);}
    }
}
