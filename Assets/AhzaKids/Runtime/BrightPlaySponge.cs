using UnityEngine;
namespace AhzaKids
{
    // Original rounded sponge graphic. A single small texture, created lazily on first wash.
    internal sealed class BrightPlaySponge : System.IDisposable
    {
        readonly Texture2D texture;
        public Sprite Sprite {get;}
        public BrightPlaySponge()
        {
            const int w=128,h=84;
            texture=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Bright Play sponge",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var px=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float dx=Mathf.Abs(x-63.5f)-43,dy=Mathf.Abs(y-41.5f)-20;
                float sdf=new Vector2(Mathf.Max(dx,0),Mathf.Max(dy,0)).magnitude+Mathf.Min(Mathf.Max(dx,dy),0)-17;
                float a=Mathf.Clamp01(.5f-sdf);
                if(a<=0)continue;
                float t=Mathf.Clamp01((y-7)/70f);
                Color c=Color.Lerp(new Color32(232,153,28,255),new Color32(255,226,101,255),Mathf.SmoothStep(0,1,t));
                if(y<21)c=Color.Lerp(new Color32(42,160,130,255),new Color32(101,220,155,255),Mathf.Clamp01((y-5)/16f));
                else{
                    int gx=x/15,gy=y/13;uint hash=unchecked((uint)(gx*73856093^gy*19349663));hash^=hash>>13;
                    float ox=x%15-7+(int)(hash&3)-1,oy=y%13-6+(int)((hash>>3)&3)-1;
                    float r=1.4f+(hash%3)*.45f;
                    float pore=Mathf.Clamp01(r+.7f-Mathf.Sqrt(ox*ox+oy*oy));
                    c=Color.Lerp(c,new Color32(207,140,26,255),pore*.55f);
                }
                float shine=Mathf.Clamp01(1-Mathf.Abs(y-68)/5f)*.24f*Mathf.Clamp01(1-Mathf.Abs(x-64)/55f);
                c=Color.Lerp(c,Color.white,shine);c.a=a;px[y*w+x]=c;
            }
            texture.SetPixels32(px);texture.Apply(false,true);
            Sprite=UnityEngine.Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        }
        public void Dispose(){BrightPlayPaint.Release(Sprite);BrightPlayPaint.Release(texture);}
    }
}
