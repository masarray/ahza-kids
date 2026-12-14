using UnityEngine;

namespace AhzaKids
{
    // Bounded reusable visual pools; no particle allocation or physics mutation during driving.
    internal sealed class FleetDriveEffects : System.IDisposable
    {
        const int SmokeCapacity=12,DropCapacity=24;
        sealed class Particle { public SpriteRenderer sr; public Vector3 velocity; public float age,duration,size,alpha; public Color color; }
        readonly GameObject root;
        readonly Transform body;
        readonly SpriteRenderer beam,head,tail;
        readonly Particle[] smoke=new Particle[SmokeCapacity],drops=new Particle[DropCapacity];
        int smokeCursor,dropCursor,sequence;float emitClock;
        public int SmokeEmissions{get;private set;}
        public int BrakeEvents{get;private set;}
        public void BrakeSmoke(Vector3 point,float speed,float slip){BrakeEvents++;var p=smoke[smokeCursor];smokeCursor=(smokeCursor+1)%SmokeCapacity;p.sr.sortingOrder=46;Start(p,point+Vector3.up*.10f,new Vector3(-.85f-speed*.17f,.55f,0),.72f,.55f+.25f*slip,new Color(.90f,.93f,.96f),.85f*slip);p.sr.transform.localRotation=Quaternion.identity;}
        public int MudEvents{get;private set;}
        public int PotholeEvents{get;private set;}
        public int SmokeCount=>Count(smoke);
        public int SplashCount=>Count(drops);
        public float HeadlightAlpha=>beam.color.a;
        public float BrakeLightAlpha=>tail.enabled?tail.color.a:0;
        static int Count(Particle[] pool){int n=0;foreach(var p in pool)if(p.sr.enabled)n++;return n;}
        static SpriteRenderer Layer(Transform parent,string name,Sprite sprite,int order)
        {
            var g=new GameObject(name);g.transform.SetParent(parent,false);var sr=g.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=order;sr.enabled=false;return sr;
        }
        static void Size(SpriteRenderer sr,float width)=>sr.transform.localScale=Vector3.one*(width/Mathf.Max(.01f,sr.sprite.bounds.size.x));
        public FleetDriveEffects(Transform parent,Transform body,Sprite smokeArt,Sprite beamArt,Sprite glowArt,Sprite dropletArt)
        {
            this.body=body;root=new GameObject("Living drive effects");root.transform.SetParent(parent,false);
            for(int i=0;i<smoke.Length;i++)smoke[i]=new Particle{sr=Layer(root.transform,"Exhaust "+i,smokeArt,-1)};
            for(int i=0;i<drops.Length;i++)drops[i]=new Particle{sr=Layer(root.transform,"Road splash "+i,dropletArt,48)};
            beam=Layer(body,"Headlamp beam",beamArt,-2);head=Layer(body,"Headlamp glow",glowArt,49);tail=Layer(body,"Rear lamp glow",glowArt,49);
            Size(beam,5.2f);Size(head,.78f);Size(tail,.56f);Clear();
        }
        static void Start(Particle p,Vector3 point,Vector3 velocity,float duration,float width,Color color,float alpha)
        {
            p.sr.transform.position=point;p.velocity=velocity;p.age=0;p.duration=duration;p.size=width;p.color=color;p.alpha=alpha;
            p.sr.color=new Color(color.r,color.g,color.b,alpha);Size(p.sr,width);p.sr.enabled=true;
        }
        public void Splash(Vector3 point,float speed,bool mud)
        {
            if(speed<.35f)return;
            if(mud)MudEvents++;else PotholeEvents++;
            float force=Mathf.Clamp01(speed/11.5f);int n=mud?10:6;
            for(int j=0;j<n;j++){
                var p=drops[dropCursor];dropCursor=(dropCursor+1)%DropCapacity;
                float t=(j+.5f)/n;
                float vx=-Mathf.Lerp(.45f,2.5f,t)*(.45f+.75f*force);
                float vy=Mathf.Lerp(.65f,2.6f,Mathf.Sin(t*Mathf.PI))*(.55f+.7f*force);
                Start(p,point+Vector3.up*.06f,new Vector3(vx,vy,0),.38f+.20f*t,.12f+.16f*force*(1-t),mud?new Color(.56f,.34f,.19f):new Color(.66f,.54f,.40f),mud?.88f:.60f);
                p.sr.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(-vx,vy)*Mathf.Rad2Deg);
            }
        }
        public void Advance(float dt,float throttle,float speed,float night,string car,float brake)
        {
            // These anchors match the common 900x400 registration; raised body follows its actual transform.
            float lampY=(car=="speed"||car=="sports")?-.46f:-.30f;
            Vector3 lamp=new Vector3(3.40f,lampY,0);
            beam.transform.localPosition=lamp+new Vector3(2.38f,-.12f,0);head.transform.localPosition=lamp;
            // Figma trim rear-lamp centres, in the same 900x400 body image coordinates.
            Vector2 tailPx=car=="city"?new Vector2(86.5f,210):car=="rally"?new Vector2(78.5f,183):
                car=="speed"||car=="sports"?new Vector2(90,221):
                car=="pickup"||car=="monster"?new Vector2(78.5f,209):new Vector2(79,226);
            tail.transform.localPosition=new Vector3((tailPx.x-450)/100,(200-tailPx.y)/100,0);
            float brakeLevel=Mathf.Clamp01(brake);
            float target=Mathf.Max(night*.48f,brakeLevel*.96f);
            float alpha=Mathf.MoveTowards(tail.color.a,target,dt*(target>tail.color.a?16f:8f));
            Size(tail,Mathf.Lerp(.56f,.98f,brakeLevel));
            beam.color=new Color(1f,.96f,.77f,night*.76f);head.color=new Color(1f,.96f,.72f,night*.95f);tail.color=new Color(1f,.12f,.09f,alpha);
            beam.enabled=head.enabled=night>.005f;tail.enabled=alpha>.005f;
            emitClock+=dt;float interval=Mathf.Lerp(.60f,.15f,Mathf.Clamp01(throttle));
            if(emitClock>=interval){
                emitClock-=interval;var p=smoke[smokeCursor];smokeCursor=(smokeCursor+1)%SmokeCapacity;SmokeEmissions++;
                float variation=Mathf.Sin(++sequence*2.39f);
                p.sr.sortingOrder=-1;Start(p,body.TransformPoint(new Vector3(-3.78f,-.88f,0)),new Vector3(-.45f-speed*.095f,.28f+.10f*variation,0),.78f+.10f*variation,.25f+.16f*throttle,new Color(.86f,.91f,.95f),.20f+.16f*throttle);
                p.sr.transform.localRotation=Quaternion.identity;
            }
            foreach(var p in smoke)if(p.sr.enabled){
                p.age+=dt;float t=p.age/p.duration;if(t>=1){p.sr.enabled=false;continue;}
                p.sr.transform.position+=p.velocity*dt;Size(p.sr,p.size*(1+1.65f*t));p.sr.color=new Color(p.color.r,p.color.g,p.color.b,p.alpha*(1-t)*(1-t));
            }
            foreach(var p in drops)if(p.sr.enabled){
                p.age+=dt;float t=p.age/p.duration;if(t>=1){p.sr.enabled=false;continue;}
                p.velocity.y-=8.2f*dt;p.sr.transform.position+=p.velocity*dt;
                p.sr.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(-p.velocity.x,p.velocity.y)*Mathf.Rad2Deg);
                p.sr.color=new Color(p.color.r,p.color.g,p.color.b,p.alpha*Mathf.Clamp01((1-t)*2));
            }
        }
        public void Clear(){emitClock=0;foreach(var p in smoke)p.sr.enabled=false;foreach(var p in drops)p.sr.enabled=false;beam.enabled=head.enabled=tail.enabled=false;beam.color=tail.color=new Color(1,1,1,0);}
        public void Dispose(){BrightPlayPaint.Release(root);BrightPlayPaint.Release(beam.gameObject);BrightPlayPaint.Release(head.gameObject);BrightPlayPaint.Release(tail.gameObject);}
    }
}
