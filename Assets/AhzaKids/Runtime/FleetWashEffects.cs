using UnityEngine;

namespace AhzaKids
{
    // A single fixed-size visual pool and three prebuilt audio clips. No per-stroke allocations.
    internal sealed class FleetWashEffects : System.IDisposable
    {
        public const int Capacity=36;
        readonly GameObject root;
        readonly Sprite[] art;
        readonly AudioClip[] clips=new AudioClip[3];readonly bool[] owned=new bool[3];
        readonly AudioSource source,water,sponge;
        readonly AudioClip spongeLoop,automaticChime;float scrubHold,scrubGain;
        public bool ScrubActive=>scrubHold>0;
        readonly AudioClip waterLoop;float waterHold;
        readonly SpriteRenderer[] renderers=new SpriteRenderer[Capacity];
        readonly Vector3[] velocity=new Vector3[Capacity];
        readonly float[] life=new float[Capacity],duration=new float[Capacity],size=new float[Capacity];
        readonly int[] kinds=new int[Capacity];
        readonly SpriteRenderer jet;
        public static readonly Vector3 NozzleOffset=new Vector3(-1.48f,-.70f,0);
        static readonly Vector3 MouthOffset=new Vector3(.42f,.32f,0);
        int cursor;float cooldown,visualCooldown,jetLife,jetClock;uint rng=0x815a9b37;
        public int Active { get { int n=0;for(int i=0;i<Capacity;i++)if(life[i]>0)n++;return n; } }
        public bool JetVisible=>jet.enabled;
        public bool StreamActive=>waterHold>0;
        public int RunoffCount=>CountKind(3);
        public int SplashCount=>CountKind(2);
        int CountKind(int kind){int n=0;for(int i=0;i<Capacity;i++)if(life[i]>0&&kinds[i]==kind)n++;return n;}
        public int EventCount{get;private set;}
        public int SoundCount=>clips.Length;
        public FleetWashEffects(Transform parent,Material material,Sprite bubble,Sprite stream,Sprite drop)
        {
            art=new[]{bubble,bubble,drop,drop};
            root=new GameObject("Cuci / efek");root.transform.SetParent(parent,false);
            source=root.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.volume=.6f;
            water=root.AddComponent<AudioSource>();water.playOnAwake=false;water.spatialBlend=0;water.loop=true;water.volume=0;water.priority=64;waterLoop=MakeWaterLoop();water.clip=waterLoop;
            sponge=root.AddComponent<AudioSource>();sponge.playOnAwake=false;sponge.spatialBlend=0;sponge.loop=true;sponge.volume=0;sponge.priority=72;spongeLoop=MakeSpongeLoop();sponge.clip=spongeLoop;
            automaticChime=MakeAutomaticChime();
            string[] names={"wash_sponge","wash_rinse","clean"};
            for(int i=0;i<clips.Length;i++){clips[i]=FleetAudio.Load("sfx_"+names[i]);if(!clips[i]){clips[i]=MakeSound(i);owned[i]=true;}}
            jet=Renderer("Aliran air",material,298);jet.sprite=stream;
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
        static AudioClip MakeAutomaticChime()
        {
            const int rate=22050,n=rate*6/5;var data=new float[n];
            float[] notes={1046.5f,1318.51f,1567.98f,2093f};
            for(int i=0;i<n;i++){
                float t=i/(float)rate,sum=0;
                for(int j=0;j<notes.Length;j++){
                    float u=t-j*.085f;if(u<0)continue;
                    float a=Mathf.Min(1,u/.012f)*Mathf.Exp(-u*6.2f),phase=2*Mathf.PI*notes[j]*u;
                    sum+=a*(.75f*Mathf.Sin(phase)+.16f*Mathf.Sin(phase*2.01f)*Mathf.Exp(-u*8)+.09f*Mathf.Sin(phase*3.01f)*Mathf.Exp(-u*15));
                }
                data[i]=.19f*sum*Mathf.Clamp01((1.2f-t)*12f);
            }
            var clip=AudioClip.Create("Automatic wash sparkling bells",n,1,rate,false);clip.SetData(data,0);return clip;
        }
        static AudioClip MakeWaterLoop(){const int rate=22050;var x=new float[rate*2];uint seed=12391;float slow=0,fast=0;for(int i=0;i<x.Length;i++){seed=unchecked(seed*1664525+1013904223);float n=((seed>>16)&65535)/32767.5f-1;slow+=.045f*(n-slow);fast+=.30f*(n-fast);x[i]=.62f*(fast-slow)+.15f*(n-fast);}int fade=441;for(int i=0;i<fade;i++)x[i]=Mathf.Lerp(x[x.Length-fade+i],x[i],i/(float)(fade-1));x[0]=x[x.Length-1];var clip=AudioClip.Create("Continuous rinse water",x.Length,1,rate,false);clip.SetData(x,0);return clip;}
        static AudioClip MakeSpongeLoop()
        {
            const int rate=22050,n=rate*2;var x=new float[n];uint seed=37193;float slow=0,fast=0;
            for(int i=0;i<n;i++){
                seed=unchecked(seed*1664525u+1013904223u);float noise=((seed>>16)&65535)/32767.5f-1;
                slow+=.075f*(noise-slow);fast+=.42f*(noise-fast);
                float wet=.76f+.12f*Mathf.Sin(2*Mathf.PI*1.5f*i/rate)+.08f*Mathf.Sin(2*Mathf.PI*3.5f*i/rate);
                x[i]=wet*(.85f*(fast-slow)+.13f*(noise-fast));
            }
            const int fade=441;for(int i=0;i<fade;i++)x[i]=Mathf.Lerp(x[n-fade+i],x[i],i/(float)(fade-1));x[0]=x[n-1];
            var clip=AudioClip.Create("Continuous wet sponge scrub",n,1,rate,false);clip.SetData(x,0);return clip;
        }
        void Spawn(Vector3 world,int kind,float width,float seconds,Vector3 v)
        {
            int i=cursor;cursor=(cursor+1)%Capacity;var r=renderers[i];r.sprite=art[kind];r.transform.position=world;
            size[i]=width/Mathf.Max(.01f,r.sprite.bounds.size.x);r.transform.localScale=Vector3.one*size[i]*.65f;
            r.transform.localRotation=Quaternion.Euler(0,0,(Random01()-.5f)*24);r.color=Color.white;r.enabled=true;
            life[i]=duration[i]=seconds;velocity[i]=v;kinds[i]=kind;
        }
        public void Stroke(Vector3 point,bool rinse,bool removedFoam,float scrubMotion=1f,Vector3? nozzleOrigin=null)
        {
            if(rinse){
                Vector3 origin=nozzleOrigin??(point+NozzleOffset+MouthOffset);
                Vector3 ray=point-origin;
                jet.transform.position=origin+ray*.5f;
                jet.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(ray.y,ray.x)*Mathf.Rad2Deg);
                jet.transform.localScale=Vector3.one*(ray.magnitude/jet.sprite.bounds.size.x);
                jet.color=new Color(1,1,1,.88f);jet.enabled=true;jetLife=.13f;waterHold=.18f;if(Application.isPlaying&&!water.isPlaying){water.volume=0;water.Play();}
            }
            if(cooldown<=0){
                cooldown=.20f;EventCount++;
                // Event accounting is independent of the continuous scrub voice.
            }
            if(!rinse){scrubHold=.14f;scrubGain=Mathf.Lerp(.14f,.52f,Mathf.Clamp01(scrubMotion));if(Application.isPlaying&&!sponge.isPlaying){sponge.volume=0;sponge.Play();}}
            if(visualCooldown>0)return;
            visualCooldown=rinse?.075f:.16f;
            if(rinse){
                // Ballistic impact droplets plus slower gravity-fed runoff. Foam fragments only
                // when the actual persistent layer has been removed by the rinse brush.
                for(int j=0;j<3;j++){
                    float x=(Random01()-.5f)*.50f,y=(Random01()-.5f)*.24f;
                    Spawn(point+new Vector3(x,y,0),2,.085f+.10f*Random01(),.30f+.16f*Random01(),new Vector3(x*3,.4f+Random01()*.75f,0));
                }
                for(int j=0;j<2;j++){
                    float x=(Random01()-.5f)*.34f;
                    Spawn(point+new Vector3(x,-.12f,0),3,.09f+.07f*Random01(),.65f+.30f*Random01(),new Vector3(x*.22f,-.25f-.18f*Random01(),0));
                }
                if(removedFoam)Spawn(point,0,.12f+.16f*Random01(),.44f,new Vector3((Random01()-.5f)*.7f,.35f,0));
            }else for(int j=0;j<4;j++){
                float x=(Random01()-.5f)*.64f,y=(Random01()-.5f)*.30f;
                Spawn(point+new Vector3(x,y,0),j<2?1:0,.13f+.29f*Random01(),.65f+.4f*Random01(),new Vector3(x*.5f,.28f+Random01()*.48f,0));
            }
        }
        public void Complete(Vector3 point,bool automatic=false)
        {
            EventCount++;cooldown=.43f;StopStream();water.Stop();sponge.Stop();water.volume=sponge.volume=0;
            if(Application.isPlaying){source.Stop();source.priority=32;source.volume=.95f;source.clip=automatic?automaticChime:clips[2];source.Play();
                if(automatic)Debug.Log("AHZA_FIELD_AUTOWASH_CHIME "+(source.isPlaying?1:0)+" "+source.clip.samples+" "+source.clip.frequency);}
            for(int j=0;j<10;j++){float a=j*Mathf.PI*.2f;Spawn(point,0,.30f+.14f*Random01(),.8f,new Vector3(Mathf.Cos(a)*1.4f,Mathf.Sin(a)*.75f+.8f,0));}
        }
        public void StopStream(){jetLife=0;jetClock=0;visualCooldown=0;jet.enabled=false;waterHold=0;scrubHold=0;}
        public void Advance(float dt)
        {
            if(dt<=0)return;scrubHold=Mathf.Max(0,scrubHold-dt);sponge.volume=Mathf.MoveTowards(sponge.volume,scrubHold>0?scrubGain:0,dt*(scrubHold>0?5f:3.5f));if(scrubHold<=0&&sponge.volume<=.001f&&sponge.isPlaying)sponge.Stop();waterHold=Mathf.Max(0,waterHold-dt);water.volume=Mathf.MoveTowards(water.volume,waterHold>0?.60f:0,dt*8);if(water.volume<=.001f&&waterHold<=0&&water.isPlaying)water.Stop();cooldown=Mathf.Max(0,cooldown-dt);visualCooldown=Mathf.Max(0,visualCooldown-dt);jetLife=Mathf.Max(0,jetLife-dt);if(jetLife<=0)jet.enabled=false;
            if(jet.enabled){jetClock+=dt;var jc=jet.color;jc.a=.78f+.10f*Mathf.Sin(jetClock*29f);jet.color=jc;}
            for(int i=0;i<Capacity;i++){
                if(life[i]<=0)continue;life[i]=Mathf.Max(0,life[i]-dt);var r=renderers[i];if(life[i]<=0){r.enabled=false;continue;}
                float t=1-life[i]/duration[i];r.transform.position+=velocity[i]*dt;
                if(kinds[i]==2)velocity[i].y-=5.8f*dt;
                else if(kinds[i]==3)velocity[i].y=Mathf.Max(-2.5f,velocity[i].y-2.8f*dt);
                else velocity[i].x+=Mathf.Sin(t*Mathf.PI*2+i)*dt*.10f;
                float growth=Mathf.Lerp(.65f,1.12f,Mathf.SmoothStep(0,1,Mathf.Min(1,t*4)));
                r.transform.localScale=kinds[i]==3?new Vector3(size[i]*.70f,size[i]*(1+Mathf.Abs(velocity[i].y)*.32f),size[i]):Vector3.one*size[i]*growth;
                var c=r.color;c.a=Mathf.Min(1,life[i]/.24f)*(kinds[i]>=2?.80f:.91f);r.color=c;
            }
        }
        public void Clear(){source.Stop();water.Stop();sponge.Stop();sponge.volume=0;water.volume=0;cooldown=0;StopStream();for(int i=0;i<Capacity;i++){life[i]=0;renderers[i].enabled=false;}}
        public void Dispose(){Clear();BrightPlayPaint.Release(waterLoop);BrightPlayPaint.Release(spongeLoop);BrightPlayPaint.Release(automaticChime);for(int i=0;i<clips.Length;i++)if(owned[i])BrightPlayPaint.Release(clips[i]);BrightPlayPaint.Release(root);}
    }
}
