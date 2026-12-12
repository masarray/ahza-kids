using UnityEngine;

namespace AhzaKids
{
    // A single fixed-size visual pool and three prebuilt audio clips. No per-stroke allocations.
    internal sealed class FleetWashEffects : System.IDisposable
    {
        public const int Capacity=36;
        readonly GameObject root;
        readonly Sprite[] art;
        readonly AudioClip[] clips=new AudioClip[3];
        readonly AudioSource source;
        readonly SpriteRenderer[] renderers=new SpriteRenderer[Capacity];
        readonly Vector3[] velocity=new Vector3[Capacity];
        readonly float[] life=new float[Capacity],duration=new float[Capacity],size=new float[Capacity];
        readonly int[] kinds=new int[Capacity];
        readonly SpriteRenderer jet;
        int cursor;float cooldown,jetLife;uint rng=0x815a9b37;
        public int Active { get { int n=0;for(int i=0;i<Capacity;i++)if(life[i]>0)n++;return n; } }
        public bool JetVisible=>jet.enabled;
        public int EventCount{get;private set;}
        public int SoundCount=>clips.Length;
        public FleetWashEffects(Transform parent,Material material,Sprite bubble,Sprite foam,Sprite water)
        {
            art=new[]{bubble,foam,water};
            root=new GameObject("Cuci / efek");root.transform.SetParent(parent,false);
            source=root.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.volume=.6f;
            for(int i=0;i<clips.Length;i++)clips[i]=MakeSound(i);
            jet=Renderer("Aliran air",material,298);jet.sprite=water;
            for(int i=0;i<Capacity;i++)renderers[i]=Renderer("Wash particle "+i,material,296);
        }
        SpriteRenderer Renderer(string name,Material material,int order)
        {
            var g=new GameObject(name);g.transform.SetParent(root.transform,false);
            var r=g.AddComponent<SpriteRenderer>();r.sharedMaterial=material;r.sortingOrder=order;r.enabled=false;return r;
        }
        float Random01(){rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;return (rng&0xffff)/65535f;}
        static AudioClip MakeSound(int kind)
        {
            const int rate=22050;int n=(int)(rate*(kind==2?.42f:.19f));var data=new float[n];uint seed=0xa613bc21;float low=0;
            for(int i=0;i<n;i++){
                float t=i/(float)rate,u=i/(float)(n-1);seed=unchecked(seed*1664525+1013904223);
                float noise=((seed>>16)&65535)/32767.5f-1;low+=.13f*(noise-low);
                float envelope=Mathf.Min(1,u*15)*Mathf.Min(1,(1-u)*5);
                if(kind==0)data[i]=.20f*envelope*(low*.8f+.23f*Mathf.Sin(2*Mathf.PI*(260*t+90*t*t)));
                else if(kind==1)data[i]=.23f*envelope*(low*.7f+(noise-low)*.22f);
                else data[i]=.18f*envelope*Mathf.Pow(1-u,1.4f)*(.55f*Mathf.Sin(2*Mathf.PI*523.25f*t)+.27f*Mathf.Sin(2*Mathf.PI*659.25f*t)+.18f*Mathf.Sin(2*Mathf.PI*783.99f*t));
            }
            var clip=AudioClip.Create("Ahza wash "+kind,n,1,rate,false);clip.SetData(data,0);return clip;
        }
        void Spawn(Vector3 world,int kind,float width,float seconds,Vector3 v)
        {
            int i=cursor;cursor=(cursor+1)%Capacity;var r=renderers[i];r.sprite=art[kind];r.transform.position=world;
            size[i]=width/Mathf.Max(.01f,r.sprite.bounds.size.x);r.transform.localScale=Vector3.one*size[i]*.65f;
            r.transform.localRotation=Quaternion.Euler(0,0,(Random01()-.5f)*24);r.color=Color.white;r.enabled=true;
            life[i]=duration[i]=seconds;velocity[i]=v;kinds[i]=kind;
        }
        public void Stroke(Vector3 point,bool rinse)
        {
            if(rinse){
                jet.transform.position=point+new Vector3(-.40f,-.15f,0);jet.transform.localRotation=Quaternion.Euler(0,0,20);
                jet.transform.localScale=Vector3.one*(1.05f/jet.sprite.bounds.size.x);
                jet.color=new Color(1,1,1,.86f);jet.enabled=true;jetLife=.13f;
            }
            if(cooldown>0)return;
            cooldown=.20f;EventCount++;
            if(Application.isPlaying)source.PlayOneShot(clips[rinse?1:0],.7f);
            for(int j=0;j<5;j++){
                float x=(Random01()-.5f)*.9f,y=(Random01()-.5f)*.35f;
                int kind=rinse?2:j<2?1:0;
                Spawn(point+new Vector3(x,y,0),kind,rinse?.25f+.32f*Random01():.22f+.32f*Random01(),rinse?.35f:.70f+.35f*Random01(),new Vector3(x*.9f,rinse?.4f:.5f+Random01()*.4f,0));
            }
        }
        public void Complete(Vector3 point)
        {
            EventCount++;cooldown=.43f;StopStream();
            if(Application.isPlaying){source.Stop();source.PlayOneShot(clips[2]);}
            for(int j=0;j<10;j++){float a=j*Mathf.PI*.2f;Spawn(point,0,.30f+.14f*Random01(),.8f,new Vector3(Mathf.Cos(a)*1.4f,Mathf.Sin(a)*.75f+.8f,0));}
        }
        public void StopStream(){jetLife=0;jet.enabled=false;}
        public void Advance(float dt)
        {
            if(dt<=0)return;cooldown=Mathf.Max(0,cooldown-dt);jetLife=Mathf.Max(0,jetLife-dt);if(jetLife<=0)jet.enabled=false;
            for(int i=0;i<Capacity;i++){
                if(life[i]<=0)continue;life[i]=Mathf.Max(0,life[i]-dt);var r=renderers[i];if(life[i]<=0){r.enabled=false;continue;}
                float t=1-life[i]/duration[i];r.transform.position+=velocity[i]*dt;
                if(kinds[i]==2)velocity[i].y-=3.2f*dt;else velocity[i].x+=Mathf.Sin(t*Mathf.PI*2+i)*dt*.10f;
                r.transform.localScale=Vector3.one*size[i]*Mathf.Lerp(.65f,1.12f,Mathf.SmoothStep(0,1,Mathf.Min(1,t*4)));
                var c=r.color;c.a=Mathf.Min(1,life[i]/.24f);r.color=c;
            }
        }
        public void Clear(){source.Stop();cooldown=0;StopStream();for(int i=0;i<Capacity;i++){life[i]=0;renderers[i].enabled=false;}}
        public void Dispose(){Clear();foreach(var clip in clips)BrightPlayPaint.Release(clip);BrightPlayPaint.Release(root);}
    }
}
