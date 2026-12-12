using UnityEngine;
namespace AhzaKids
{
    internal sealed class FleetCleanShine : System.IDisposable
    {
        const int Capacity=8;
        readonly GameObject root;readonly Texture2D texture;readonly Sprite art;
        readonly SpriteRenderer[] stars=new SpriteRenderer[Capacity];
        readonly Vector3[] anchors=new Vector3[Capacity];
        int count;float age;
        public int Active{get{int n=0;for(int i=0;i<Capacity;i++)if(stars[i].enabled)n++;return n;}}
        public FleetCleanShine(Transform parent,Material material)
        {
            root=new GameObject("Kilau mobil bersih");root.transform.SetParent(parent,false);
            texture=new Texture2D(64,64,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[4096];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                float u=(x-31.5f)/31.5f,v=(y-31.5f)/31.5f;
                float r=Mathf.Sqrt(u*u+v*v);
                float core=Mathf.Clamp01((1-Mathf.Sqrt(Mathf.Abs(u))-Mathf.Sqrt(Mathf.Abs(v)))*5);
                float halo=.28f*Mathf.Pow(Mathf.Clamp01(1-r),2);
                pixels[y*64+x]=new Color32(255,247,205,(byte)Mathf.RoundToInt(Mathf.Max(core,halo)*255));
            }
            texture.SetPixels32(pixels);texture.Apply(false,true);
            art=Sprite.Create(texture,new Rect(0,0,64,64),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            for(int i=0;i<Capacity;i++){var go=new GameObject("Kilau "+i);go.transform.SetParent(root.transform,false);var s=go.AddComponent<SpriteRenderer>();s.sprite=art;s.sharedMaterial=material;s.sortingOrder=290;s.enabled=false;stars[i]=s;}
        }
        public void Begin(BrightPlayPaint mask,Transform body)
        {
            Clear();count=0;age=0;
            for(int i=0;i<Capacity;i++){
                int x=110+i*95;
                for(int y=320;y>=70;y-=20){var p=mask.WorldPixel(x,y);if(!mask.Contains(p))continue;
                    anchors[count++]=body.InverseTransformPoint(p);break;}
            }
            Advance(.025f);
        }
        public void Advance(float dt)
        {
            if(count==0)return;age+=dt;
            for(int i=0;i<count;i++){
                float t=(age-i*.095f)/.95f;var s=stars[i];
                if(t<0||t>=1){s.enabled=false;continue;}
                float e=Mathf.Sin(Mathf.PI*t);s.enabled=true;s.transform.localPosition=anchors[i];
                s.transform.localScale=Vector3.one*((.65f+.65f*(i%3)/2f)*e+.08f);
                s.transform.localRotation=Quaternion.Euler(0,0,12*i+35*t);
                s.color=new Color(1,1,1,Mathf.Clamp01(e*1.3f));
            }
            if(age>=1.8f)Clear();
        }
        public void Clear(){count=0;age=0;for(int i=0;i<Capacity;i++)stars[i].enabled=false;}
        public void Dispose(){Clear();BrightPlayPaint.Release(root);BrightPlayPaint.Release(art);BrightPlayPaint.Release(texture);}
    }
}
