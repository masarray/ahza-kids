using System;
using System.Collections.Generic;
using UnityEngine;

namespace AhzaKids
{
    // One vehicle view and one in-memory vehicle state across all activities.
    // The outdoor tile transforms and feedback pool are allocated once.
    [DisallowMultipleComponent]
    public sealed class FleetAdventure : MonoBehaviour
    {
        public enum Stage { Select,Garage,Ride,Wash }
        [SerializeField] Camera view;
        [SerializeField] Sprite garageBackground,platform,home,next;
        [SerializeField] Sprite[] paintIcons,wheelStyles,decals,upgrades;
        static readonly Color32[] Palette={new Color32(248,56,56,255),new Color32(248,136,40,255),new Color32(248,200,40,255),new Color32(168,248,72,255),new Color32(8,184,248,255),new Color32(168,120,248,255)};
        const float Tile=16,Period=48,CarX=-2.15f,Ground=-2.85f,MudAt=10,RampAt=22,RideScale=.70f;
        sealed class Strip { public SpriteRenderer a,b; public float offset,ratio; }
        sealed class Control { public SpriteRenderer sprite; public int modes; public Action action; }
        sealed class State { public int wheel,sticker,upgrade; public BrightPlayPaint mask,dirt; public int seeded; }
        readonly List<Control> controls=new List<Control>(16);
        readonly Strip[] strips=new Strip[3];
        State[] states;
        FleetVehicleView fleet;
        Transform outdoor,garage;
        SpriteRenderer mud,ramp,driver,decal,upgrade,spongeTray,spongeHeld;
        Sprite happy,blink;
        BrightPlayFeedback feedback;
        BrightPlaySponge sponge;
        AudioSource motor,horn;
        AudioClip motorClip,hornClip;
        float speed,phase,angle,jump=-1,blinkClock;
        double distance;
        int laps,mudHits,jumps;
        bool running,ready,attempted,hadTouch,washing;
        int finger=-1;
        Vector3 lastWash;
        public Stage Mode{get;private set;}
        public FleetVehicleView Fleet=>fleet;
        public float Speed=>speed;
        public float Phase=>phase;
        public double Distance=>distance;
        public int Laps=>laps;
        public int MudHits=>mudHits;
        public int Jumps=>jumps;
        public int DirtPixels=>ready?states[fleet.SelectedIndex].dirt?.Count??0:0;
        public bool Dirty=>DirtPixels>0;
        public bool MudIntegrity=>!ready||states[fleet.SelectedIndex].dirt==null||states[fleet.SelectedIndex].dirt.Integrity();
        public int WheelChoice=>ready?states[fleet.SelectedIndex].wheel:0;
        public int StickerChoice=>ready?states[fleet.SelectedIndex].sticker:0;
        public int UpgradeChoice=>ready?states[fleet.SelectedIndex].upgrade:0;
        public float RoadOffset=>strips[2]?.offset??0;
        public float RoadTileSpacing=>strips[2]==null?0:strips[2].b.transform.localPosition.x-strips[2].a.transform.localPosition.x;
        public float JumpHeight=>jump<0?0:Mathf.Sin(Mathf.PI*Mathf.Clamp01(jump/1.05f))*1.05f;
        public void Configure(Camera c,Sprite bg,Sprite stage,Sprite back,Sprite forward,Sprite[] colors,Sprite[] wheels,Sprite[] stickers,Sprite[] extras)
        {view=c;garageBackground=bg;platform=stage;home=back;next=forward;paintIcons=colors;wheelStyles=wheels;decals=stickers;upgrades=extras;}
        static Sprite Art(string key)=>Resources.Load<Sprite>("AhzaWorld/"+key);
        static bool Valid(Sprite[] a,int n){if(a==null||a.Length!=n)return false;foreach(var x in a)if(!x)return false;return true;}
        static void Fit(SpriteRenderer sr,float width){sr.transform.localScale=Vector3.one*(width/Mathf.Max(.01f,sr.sprite.bounds.size.x));}
        SpriteRenderer Layer(Transform parent,string name,Sprite art,int order,Vector3 pos,float width)
        {
            var g=new GameObject(name);g.transform.SetParent(parent,false);var sr=g.AddComponent<SpriteRenderer>();
            sr.sprite=art;sr.sortingOrder=order;if(art)Fit(sr,width);g.transform.localPosition=pos;return sr;
        }
        Transform Group(string name){var g=new GameObject(name);g.transform.SetParent(transform,false);return g.transform;}
        static int Bit(Stage s)=>1<<(int)s;
        void Button(string name,Sprite art,float x,float y,float width,int modes,Action action,bool flip=false)
        {
            var sr=Layer(transform,name,art,310,new Vector3(x,y,0),width);sr.flipX=flip;
            controls.Add(new Control{sprite=sr,modes=modes,action=action});
        }
        public bool Initialize()
        {
            if(attempted)return ready;attempted=true;
            if(!view||!garageBackground||!platform||!home||!next||!Valid(paintIcons,6)||!Valid(wheelStyles,4)||!Valid(decals,2)||!Valid(upgrades,2))return false;
            var sky=Art("sky");var far=Art("far");var middle=Art("middle");var road=Art("road");var mudArt=Art("mud");var rampArt=Art("ramp");var go=Art("go");var stop=Art("stop");var beep=Art("horn");happy=Art("driver-happy");blink=Art("driver-blink");
            foreach(var s in new[]{sky,far,middle,road,mudArt,rampArt,go,stop,beep,happy,blink})if(!s)return false;
            view.orthographic=true;view.orthographicSize=4.5f;view.aspect=16f/9;view.transform.position=new Vector3(0,0,-10);
            outdoor=Group("Meadow Drive");garage=Group("Fleet Garage");
            Layer(outdoor,"Sky",sky,-100,Vector3.zero,Tile);
            var tiles=new[]{far,middle,road};var rates=new[]{.18f,.50f,1f};
            for(int i=0;i<3;i++){
                int order=-90+i*10;
                strips[i]=new Strip{a=Layer(outdoor,"Strip "+i+" A",tiles[i],order,Vector3.zero,Tile),b=Layer(outdoor,"Strip "+i+" B",tiles[i],order,new Vector3(Tile,0,0),Tile),ratio=rates[i]};
            }
            mud=Layer(outdoor,"Mud puddle",mudArt,-20,Vector3.zero,3.06f);
            ramp=Layer(outdoor,"Ramp",rampArt,-19,Vector3.zero,2.55f);
            Layer(garage,"Garage wall",garageBackground,-100,Vector3.zero,16);
            Layer(garage,"Platform",platform,-10,new Vector3(0,-1.22f,0),8.5f);
            fleet=Group("Current vehicle").gameObject.AddComponent<FleetVehicleView>();
            if(!fleet.Initialize())return false;
            states=new State[fleet.Count];for(int i=0;i<states.Length;i++)states[i]=new State();
            driver=Layer(fleet.Body.transform,"Fox driver",happy,5,Vector3.zero,.60f);
            decal=Layer(fleet.Body.transform,"Selected decal",null,9,Vector3.zero,1);
            upgrade=Layer(fleet.Body.transform,"Selected upgrade",null,10,Vector3.zero,1);
            feedback=new BrightPlayFeedback(transform,fleet.Body.sharedMaterial);sponge=new BrightPlaySponge();
            spongeTray=Layer(transform,"Sponge",sponge.Sprite,305,new Vector3(0,-3.45f,0),1.30f);
            spongeHeld=Layer(transform,"Held sponge",sponge.Sprite,306,Vector3.zero,.90f);spongeHeld.enabled=false;
            motor=gameObject.AddComponent<AudioSource>();motor.playOnAwake=false;motor.loop=true;motor.spatialBlend=0;motor.volume=0;
            horn=gameObject.AddComponent<AudioSource>();horn.playOnAwake=false;horn.spatialBlend=0;horn.volume=.32f;
            motorClip=MakeSound(false);hornClip=MakeSound(true);motor.clip=motorClip;
            int select=Bit(Stage.Select),work=Bit(Stage.Garage),ride=Bit(Stage.Ride),wash=Bit(Stage.Wash);
            Button("Home",home,-7.05f,3.56f,1.02f,work|ride|wash,()=>Enter(Stage.Select));
            Button("Next",next,7.05f,3.56f,1.02f,select|work|ride|wash,Next);
            Button("Previous car",next,-6.1f,.3f,1.15f,select,()=>SelectVehicle((fleet.SelectedIndex+fleet.Count-1)%fleet.Count),true);
            Button("Next car",next,6.1f,.3f,1.15f,select,()=>SelectVehicle((fleet.SelectedIndex+1)%fleet.Count));
            for(int i=0;i<6;i++){int c=i;Button("Coat "+i,paintIcons[i],(i-2.5f)*1.53f,-3.48f,.94f,work,()=>Paint(c));}
            Button("Wheel options",wheelStyles[0],-3.4f,-2.23f,.98f,work,CycleWheel);
            Button("Sticker options",decals[0],0,-2.23f,.77f,work,CycleSticker);
            Button("Upgrade options",upgrades[1],3.4f,-2.23f,1.06f,work,CycleUpgrade);
            Button("Stop",stop,-6.69f,-3.42f,1.28f,ride,()=>SetRunning(false));
            Button("Horn",beep,0,-3.42f,1.15f,ride,Honk);
            Button("Drive",go,6.65f,-3.42f,1.30f,ride,()=>SetRunning(true));
            ready=true;Enter(Stage.Select);return true;
        }
        void Start(){if(!Initialize())Debug.LogError("Fleet adventure registration failed",this);}
        static AudioClip MakeSound(bool isHorn)
        {
            const int rate=22050;int count=isHorn?5512:rate;var a=new float[count];
            for(int i=0;i<count;i++){float t=i/(float)rate;if(isHorn){float u=i/(float)(count-1);float e=Mathf.Min(1,u*15)*Mathf.Min(1,(1-u)*7);a[i]=.45f*e*(.7f*Mathf.Sin(2*Mathf.PI*392*t)+.3f*Mathf.Sin(2*Mathf.PI*523*t));}
                else a[i]=.48f*Mathf.Sin(2*Mathf.PI*55*t)+.15f*Mathf.Sin(2*Mathf.PI*110*t)+.07f*Mathf.Sin(2*Mathf.PI*165*t);}
            var c=AudioClip.Create(isHorn?"Friendly horn":"Soft engine loop",count,1,rate,false);c.SetData(a,0);return c;
        }
        void FitDriverAndAccessories()
        {
            var s=states[fleet.SelectedIndex];
            float width=fleet.SelectedId=="speed"?.44f:fleet.SelectedId=="rally"?.60f:.52f;
            driver.sprite=happy;Fit(driver,width);
            driver.transform.localPosition=fleet.Seat-fleet.Body.transform.localPosition;
            driver.enabled=true;
            fleet.SetWheelStyle(s.wheel==0?fleet.DefaultWheel:wheelStyles[s.wheel-1]);
            decal.enabled=s.sticker>0;
            if(decal.enabled){decal.sprite=decals[s.sticker-1];Fit(decal,.62f);decal.transform.localPosition=fleet.DecalSocket-fleet.Body.transform.localPosition;}
            upgrade.enabled=s.upgrade>0;
            if(upgrade.enabled){upgrade.sprite=upgrades[s.upgrade-1];Fit(upgrade,.96f);
                Vector3 point=s.upgrade==1?fleet.BoostSocket:fleet.RoofSocket;
                upgrade.transform.localPosition=point-fleet.Body.transform.localPosition+(s.upgrade==1?new Vector3(-.30f,0,0):Vector3.up*upgrade.sprite.bounds.size.y*upgrade.transform.localScale.y*.40f);}
            foreach(var st in states)st.dirt?.SetVisible(st==s);
        }
        public bool SelectVehicle(int i)
        {
            if(!ready||Mode!=Stage.Select||!fleet.Select(i))return false;
            FitDriverAndAccessories();return true;
        }
        public void Paint(int color){if(ready&&Mode==Stage.Garage&&color>=0&&color<Palette.Length){fleet.SetPaint(Palette[color]);feedback.Emit(fleet.Body.bounds.center,Palette[color],0);}}
        public void CycleWheel(){if(!ready||Mode!=Stage.Garage)return;var s=states[fleet.SelectedIndex];s.wheel=(s.wheel+1)%5;FitDriverAndAccessories();}
        public void CycleSticker(){if(!ready||Mode!=Stage.Garage)return;var s=states[fleet.SelectedIndex];s.sticker=(s.sticker+1)%3;FitDriverAndAccessories();}
        public void CycleUpgrade(){if(!ready||Mode!=Stage.Garage)return;var s=states[fleet.SelectedIndex];s.upgrade=(s.upgrade+1)%3;FitDriverAndAccessories();}
        public void Next(){if(!ready)return;Enter(Mode==Stage.Select?Stage.Garage:Mode==Stage.Garage?Stage.Ride:Mode==Stage.Ride?Stage.Wash:Stage.Ride);}
        public void Enter(Stage stage)
        {
            if(!ready||(int)stage<0||(int)stage>3)return;
            Mode=stage;running=false;speed=0;jump=-1;washing=false;finger=-1;spongeHeld.enabled=false;feedback.Clear();if(motor.isPlaying)motor.Stop();
            bool ride=stage==Stage.Ride;outdoor.gameObject.SetActive(ride);garage.gameObject.SetActive(!ride);
            fleet.transform.localPosition=ride?new Vector3(CarX,Ground,0):new Vector3(0,-.78f,0);
            fleet.transform.localScale=Vector3.one*(ride?RideScale:.92f);
            fleet.transform.localRotation=Quaternion.identity;fleet.SetSuspension(0,0,0,0);fleet.SetWheelAngle(0);
            FitDriverAndAccessories();foreach(var b in controls)b.sprite.enabled=(b.modes&Bit(stage))!=0;
            spongeTray.enabled=stage==Stage.Wash;if(ride){EnsureDirt();UpdateWorld();}
        }
        void EnsureDirt()
        {
            var s=states[fleet.SelectedIndex];if(s.dirt!=null)return;
            s.mask=new BrightPlayPaint(fleet.Body,fleet.PaintMask);
            s.dirt=new BrightPlayPaint(fleet.Body,fleet.PaintMask,7,s.mask);s.dirt.PrepareDirt();
        }
        void MudContact()
        {
            EnsureDirt();var s=states[fleet.SelectedIndex];if(s.dirt.Count==0){s.dirt.SeedDirt();s.seeded=s.dirt.Count;}
            mudHits++;feedback.Emit(fleet.FrontWheel.position,new Color32(182,133,79,255),2);
        }
        public void SetRunning(bool value){if(ready&&Mode==Stage.Ride)running=value;}
        public void Honk(){if(!ready||Mode!=Stage.Ride)return;if(Application.isPlaying)horn.PlayOneShot(hornClip);feedback.Emit(driver.bounds.center,new Color32(255,228,120,255),1);}
        static float Relative(float at,float now)=>Mathf.Repeat(at-now+Period*.5f,Period)-Period*.5f;
        static bool Crosses(float before,float advance,float at){float d=Mathf.Repeat(at-before,Period);return d>0&&d<=advance;}
        void UpdateWorld()
        {
            foreach(var strip in strips){
                strip.a.transform.localPosition=new Vector3(-strip.offset,0,0);
                strip.b.transform.localPosition=new Vector3(Tile-strip.offset,0,0);
            }
            mud.transform.localPosition=new Vector3(CarX+Relative(MudAt,phase),Ground+.10f,0);
            ramp.transform.localPosition=new Vector3(CarX+Relative(RampAt,phase),Ground+.39f,0);
        }
        public void Advance(float dt)
        {
            if(!ready||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;dt=Mathf.Min(.1f,dt);
            blinkClock=Mathf.Repeat(blinkClock+dt,3.7f);driver.sprite=blinkClock>3.54f?blink:happy;
            feedback.Advance(dt);
            if(Mode==Stage.Wash)states[fleet.SelectedIndex].dirt?.Flush();
            if(Mode!=Stage.Ride)return;
            speed=Mathf.MoveTowards(speed,running?6.2f:0,(running?3.5f:7f)*dt);
            float step=speed*dt,old=phase;distance+=step;phase+=step;
            if(phase>=Period){phase-=Period;laps++;}
            if(Crosses(old,step,MudAt-1.5f))MudContact();
            if(Crosses(old,step,RampAt-1.5f)){jump=0;jumps++;feedback.Emit(fleet.FrontWheel.position,new Color32(255,233,161,255),3);}
            foreach(var strip in strips)strip.offset=Mathf.Repeat(strip.offset+step*strip.ratio,Tile);
            angle=Mathf.Repeat(angle-step/(.75f*RideScale)*Mathf.Rad2Deg,360);fleet.SetWheelAngle(angle);
            if(jump>=0){jump+=dt;if(jump>=1.05f)jump=-1;}
            float effort=speed/6.2f;float rear=.025f*effort*Mathf.Sin(phase*5),front=.025f*effort*Mathf.Sin(phase*5+1.4f);
            float lean=(front-rear)*18+(jump<0?0:Mathf.Sin(2*Mathf.PI*jump/1.05f)*8);
            fleet.transform.localPosition=new Vector3(CarX,Ground+JumpHeight,0);
            fleet.SetSuspension(rear,front,(rear+front)*.5f,lean);
            UpdateWorld();
            if(Application.isPlaying){motor.pitch=.8f+effort*.55f;motor.volume=effort*.13f;if(speed>.03f&&!motor.isPlaying)motor.Play();else if(speed<=.03f&&motor.isPlaying)motor.Stop();}
        }
        public bool Scrub(Vector3 from,Vector3 to)
        {
            if(!ready||Mode!=Stage.Wash||!Dirty)return false;
            var s=states[fleet.SelectedIndex];if(!s.dirt.Contains(to)||!s.dirt.Scrub(from,to))return false;
            if(s.dirt.Count<=Mathf.Max(1,s.seeded/50)){s.dirt.Clear();feedback.Emit(to,new Color32(235,255,250,255),3);}
            else feedback.Emit(to,new Color32(180,239,255,255),0);return true;
        }
        public Vector3 WashPixel(int x,int y)=>states[fleet.SelectedIndex].dirt.WorldPixel(x,y);
        bool WorldPoint(Vector2 screen,out Vector3 p)
        {
            p=Vector3.zero;if(!view.pixelRect.Contains(screen))return false;
            p=view.ScreenToWorldPoint(new Vector3(screen.x,screen.y,-view.transform.position.z));p.z=0;return true;
        }
        bool Press(Vector2 screen)
        {
            if(!WorldPoint(screen,out var p))return false;
            foreach(var b in controls)if(b.sprite.enabled&&b.sprite.bounds.Contains(p)){b.action();return true;}
            if(Mode==Stage.Wash){washing=true;lastWash=p;spongeHeld.enabled=true;spongeHeld.transform.position=p+Vector3.up*.25f;Scrub(p,p);return true;}return false;
        }
        void Move(Vector2 screen){if(!washing||!WorldPoint(screen,out var p))return;spongeHeld.transform.position=p+Vector3.up*.25f;Scrub(lastWash,p);lastWash=p;}
        void Release(){washing=false;if(spongeHeld)spongeHeld.enabled=false;}
        void OnApplicationFocus(bool focus){if(!focus){running=false;finger=-1;Release();}}
        void Update()
        {
            if(!ready)return;
            // Letterbox rather than crop controls on phones/tablets of different aspect.
            float a=Screen.width/(float)Mathf.Max(1,Screen.height),target=16f/9f;
            view.rect=a>target?new Rect((1-target/a)*.5f,0,target/a,1):new Rect(0,(1-a/target)*.5f,1,a/target);
            Advance(Time.deltaTime);
#if ENABLE_LEGACY_INPUT_MANAGER
            if(Input.touchCount>0){hadTouch=true;
                for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(finger<0&&t.phase==TouchPhase.Began){finger=t.fingerId;Press(t.position);}
                    if(t.fingerId!=finger)continue;if(t.phase==TouchPhase.Moved||t.phase==TouchPhase.Stationary)Move(t.position);
                    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){Release();finger=-1;}}
            }else if(hadTouch){finger=-1;Release();if(!Input.GetMouseButton(0))hadTouch=false;}
            else {if(Input.GetMouseButtonDown(0))Press(Input.mousePosition);else if(Input.GetMouseButton(0))Move(Input.mousePosition);if(Input.GetMouseButtonUp(0))Release();}
#endif
        }
        void OnDestroy()
        {
            if(states!=null)foreach(var s in states){s.dirt?.Dispose();s.mask?.Dispose();}
            feedback?.Dispose();sponge?.Dispose();BrightPlayPaint.Release(motorClip);BrightPlayPaint.Release(hornClip);
        }
    }
}
