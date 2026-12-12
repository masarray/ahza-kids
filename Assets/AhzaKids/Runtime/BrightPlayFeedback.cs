using UnityEngine;
namespace AhzaKids
{
    internal sealed class BrightPlayFeedback : System.IDisposable
    {
        const int Capacity=12;
        readonly GameObject root;readonly AudioSource[] voices=new AudioSource[3];
        readonly AudioClip[] clips=new AudioClip[4];readonly bool[] owned=new bool[4];readonly SpriteRenderer[] particles=new SpriteRenderer[Capacity];
        readonly Vector3[] velocity=new Vector3[Capacity];readonly float[] life=new float[Capacity];
        readonly Texture2D texture;readonly Sprite sprite;float cooldown;int sequence;
        public int EventCount{get;private set;}
        public int Active{get{int n=0;for(int i=0;i<Capacity;i++)if(life[i]>0)n++;return n;}}
        public int ClipCount=>clips.Length;
        public BrightPlayFeedback(Transform parent,Material material)
        {
            root=new GameObject("Runtime_Feedback");root.transform.SetParent(parent,false);
            for(int i=0;i<voices.Length;i++){var v=root.AddComponent<AudioSource>();v.playOnAwake=false;v.loop=false;v.spatialBlend=0;v.volume=.42f;voices[i]=v;}
            string[] names={"paint","wheel","sticker","reward"};
            for(int i=0;i<clips.Length;i++){clips[i]=FleetAudio.Load("sfx_"+names[i]);if(!clips[i]){clips[i]=MakeClip(i);owned[i]=true;}}
            texture=new Texture2D(24,24,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var px=new Color32[576];for(int y=0;y<24;y++)for(int x=0;x<24;x++){float dx=Mathf.Abs(x-11.5f),dy=Mathf.Abs(y-11.5f);px[y*24+x]=new Color32(255,255,255,(byte)(Mathf.Clamp01((11.3f-dx-dy+Mathf.Min(dx,dy)*.35f)*1.2f)*255));}
            texture.SetPixels32(px);texture.Apply(false,false);sprite=Sprite.Create(texture,new Rect(0,0,24,24),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            for(int i=0;i<Capacity;i++){var go=new GameObject("Spark_"+i);go.transform.SetParent(root.transform,false);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;sr.sortingOrder=275;sr.enabled=false;particles[i]=sr;}
        }
        static AudioClip MakeClip(int kind)
        {
            const int rate=22050;int n=Mathf.RoundToInt(rate*(kind==0?.11f:.24f));var data=new float[n];
            for(int i=0;i<n;i++){float t=i/(float)rate,u=i/(float)(n-1),f=kind==0?390:kind==1?490:kind==2?580:450;float phase=2*Mathf.PI*(f*t+(kind==0?340:620)*t*t);data[i]=.19f*Mathf.Min(1,u*18)*Mathf.Pow(1-u,2)*(.8f*Mathf.Sin(phase)+.2f*Mathf.Sin(phase*1.5f));}
            var c=AudioClip.Create("Ahza feedback "+kind,n,1,rate,false);c.SetData(data,0);return c;
        }
        public void PlayClick(){if(!Application.isPlaying)return;foreach(var voice in voices)if(!voice.isPlaying){voice.PlayOneShot(clips[0],.62f);break;}}
        public void Emit(Vector3 world,Color color,int kind,bool audible=true)
        {
            if(kind==0&&cooldown>0)return;cooldown=kind==0?.11f:.18f;EventCount++;
            if(audible&&Application.isPlaying){foreach(var v in voices){if(v.isPlaying)continue;v.clip=clips[Mathf.Clamp(kind,0,3)];v.Play();break;}}
            int count=kind==0?3:8;
            for(int j=0;j<count;j++){int i=sequence;sequence=(sequence+1)%Capacity;float angle=j/(float)count*Mathf.PI*2+sequence*.37f;var sr=particles[i];sr.transform.position=world;sr.transform.localScale=Vector3.one;sr.color=Color.Lerp(color,Color.white,.32f);sr.enabled=true;life[i]=.38f;velocity[i]=new Vector3(Mathf.Cos(angle)*.65f,Mathf.Sin(angle)*.65f+.55f,0);}
        }
        public void Advance(float dt)
        {
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0)return;dt=Mathf.Min(.1f,dt);cooldown=Mathf.Max(0,cooldown-dt);
            for(int i=0;i<Capacity;i++){if(life[i]<=0)continue;life[i]=Mathf.Max(0,life[i]-dt);var sr=particles[i];if(life[i]<=0){sr.enabled=false;continue;}sr.transform.position+=velocity[i]*dt;velocity[i].y-=1.2f*dt;float a=life[i]/.38f;var c=sr.color;c.a=a;sr.color=c;sr.transform.localScale=Vector3.one*(.5f+.5f*a);}
        }
        public void Clear(){foreach(var v in voices)if(v)v.Stop();cooldown=0;for(int i=0;i<Capacity;i++){life[i]=0;if(particles[i])particles[i].enabled=false;}}
        public void Dispose(){Clear();BrightPlayPaint.Release(root);BrightPlayPaint.Release(sprite);BrightPlayPaint.Release(texture);for(int i=0;i<clips.Length;i++)if(owned[i])BrightPlayPaint.Release(clips[i]);}
    }
}
