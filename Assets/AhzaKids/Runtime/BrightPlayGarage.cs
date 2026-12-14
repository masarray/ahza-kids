using System;
using UnityEngine;
namespace AhzaKids
{
    [DisallowMultipleComponent,RequireComponent(typeof(BrightPlayMotion))]
    public sealed class BrightPlayGarage : MonoBehaviour
    {
        public enum Department { Paint,Wheels,Stickers,Upgrades,Wash }
        [SerializeField] Sprite mask;
        [SerializeField] Sprite[] wheels,decals,upgrades;
        static readonly Color32[] Palette={new Color32(248,56,56,255),new Color32(248,136,40,255),new Color32(248,200,40,255),new Color32(168,248,72,255),new Color32(8,184,248,255),new Color32(168,120,248,255)};
        static readonly string[] Colors={"red","orange","yellow","lime","azure","violet"};
        static readonly string[] Tools={"brush","roller","spray","spare-wheel"};
        BrightPlayMotion motion;BrightPlayPaint paint;BrightPlayFeedback feedback;
        SpriteRenderer body,rear,front,check,sticker,rocket,spoiler,home,next,roof,glass,paintRack;
        BrightPlayHeldTool held;
        BrightPlayPaint dirt;
        BrightPlaySponge sponge;
        int initialDirt;
        public int DirtPixels=>dirt?.Count??0;
        public bool WashComplete=>initialDirt>0&&DirtPixels==0;
        public bool DirtMaskIntegrity()=>dirt!=null&&dirt.Integrity();
        bool touchSequence;
        public bool HeldToolVisible=>held!=null&&held.Visible;
        public bool HeldToolSnapped=>held!=null&&held.Snapped;
        public Vector3 HeldToolCenter=>held!=null?held.Center:Vector3.zero;
        readonly SpriteRenderer[] swatches=new SpriteRenderer[6],tray=new SpriteRenderer[4];
        readonly Sprite[] originalTools=new Sprite[4];readonly Vector3[] toolPositions=new Vector3[4],toolScales=new Vector3[4];readonly Vector3[] toolCenters=new Vector3[4];
        Sprite originalRear,originalFront;Vector3 rearScale,frontScale,checkOffset;Transform vehicle;Camera view;
        bool initialized,pressed,hasStroke;int finger=-1;Vector3 last;int color=4,tool,option;float lastAspect,spin;
        public Department Mode{get;private set;}
        public int WheelIndex{get;private set;}=-1;
        public int StickerIndex{get;private set;}=-1;
        public bool RocketAttached=>rocket&&rocket.enabled;
        public bool SpoilerAttached=>spoiler&&spoiler.enabled;
        public int PaintedPixels=>paint?.Count??0;
        public int PaintCapacity=>paint?.Capacity??0;
        public bool PaintSettled=>paint!=null&&paint.CoatSettled;
        public Color32 PaintTarget=>paint!=null?paint.Target:default;
        public int FeedbackCount=>feedback?.EventCount??0;
        public int ActiveParticles=>feedback?.Active??0;
        public int AudioClipCount=>feedback?.ClipCount??0;
        public int SelectedColor=>color;
        public int SelectedOption=>option;
        public int SelectedTool=>tool;
        public void Configure(Sprite m,Sprite[] w,Sprite[] d,Sprite[] u){if(initialized)throw new InvalidOperationException("Already initialized");mask=m;wheels=w;decals=d;upgrades=u;}
        public void SetCamera(Camera c){view=c;lastAspect=0;}
        SpriteRenderer FindSprite(string path){var t=transform.Find(path);return t?t.GetComponent<SpriteRenderer>():null;}
        SpriteRenderer Attachment(string name,string socket,int order){var target=vehicle.Find("Socket_"+socket);if(!target)throw new InvalidOperationException("Missing socket "+socket);var go=new GameObject("Runtime_"+name);go.transform.SetParent(target,false);var sr=go.AddComponent<SpriteRenderer>();sr.sortingLayerID=body.sortingLayerID;sr.sortingOrder=order;sr.sharedMaterial=body.sharedMaterial;sr.enabled=false;return sr;}
        static bool Valid(Sprite[] a,int n){if(a==null||a.Length!=n)return false;foreach(var s in a)if(!s)return false;return true;}
        public bool Initialize()
        {
            if(initialized)return true;if(!mask||!Valid(wheels,4)||!Valid(decals,2)||!Valid(upgrades,2))return false;
            motion=GetComponent<BrightPlayMotion>();vehicle=transform.Find("VehicleRoot");
            body=FindSprite("VehicleRoot/vehicle_body");rear=FindSprite("VehicleRoot/RearWheel/vehicle_wheel-rear");front=FindSprite("VehicleRoot/FrontWheel/vehicle_wheel-front");check=FindSprite("paint_check");
            paintRack=FindSprite("environment_paint-rack");roof=FindSprite("VehicleRoot/vehicle_roof");glass=FindSprite("VehicleRoot/vehicle_glass");home=FindSprite("ui_home");next=FindSprite("ui_next");
            if(!motion||!vehicle||!body||!rear||!front||!check||!paintRack||!roof||!glass||!home||!next||!motion.Initialize())return false;
            for(int i=0;i<6;i++){swatches[i]=FindSprite("paint_"+Colors[i]);if(!swatches[i])return false;}
            for(int i=0;i<4;i++){tray[i]=FindSprite("tool_"+Tools[i]);if(!tray[i])return false;originalTools[i]=tray[i].sprite;toolPositions[i]=tray[i].transform.localPosition;toolScales[i]=tray[i].transform.localScale;toolCenters[i]=transform.InverseTransformPoint(tray[i].bounds.center);}
            originalRear=rear.sprite;originalFront=front.sprite;rearScale=rear.transform.localScale;frontScale=front.transform.localScale;checkOffset=check.transform.localPosition-swatches[4].transform.localPosition;
            paint=new BrightPlayPaint(body,mask);sticker=Attachment("Sticker","door-decal",246);rocket=Attachment("Rocket","rear-boost",219);spoiler=Attachment("Spoiler","roof-spoiler",129);
            // Move the accessory contact from the sloping rear pillar onto the roof cap, without changing the canonical socket.
            spoiler.transform.localPosition=new Vector3(.80f,.25f,0);
            feedback=new BrightPlayFeedback(transform,body.sharedMaterial);held=new BrightPlayHeldTool(transform,body.sharedMaterial);initialized=true;SetMode(Department.Paint);return true;
        }
        void Start(){if(!Initialize())Debug.LogError("Bright Play gameplay configuration incomplete",this);}
        void OnDisable(){CancelPointer();if(initialized){motion.SetWheelSpeed(0);spin=0;feedback.Clear();}}
        void OnApplicationPause(bool paused){if(paused)CancelPointer();}
        void OnApplicationFocus(bool focused){if(!focused)CancelPointer();}
        void OnDestroy(){held?.Dispose();dirt?.Dispose();sponge?.Dispose();paint?.Dispose();feedback?.Dispose();if(sticker)BrightPlayPaint.Release(sticker.gameObject);if(rocket)BrightPlayPaint.Release(rocket.gameObject);if(spoiler)BrightPlayPaint.Release(spoiler.gameObject);}
        static bool Hit(SpriteRenderer r,Vector3 p){if(!r||!r.enabled)return false;var b=r.bounds;return p.x>=b.min.x&&p.x<=b.max.x&&p.y>=b.min.y&&p.y<=b.max.y;}
        static void Fit(SpriteRenderer r,Sprite s,float w,float h){r.sprite=s;float scale=Mathf.Min(w/s.bounds.size.x,h/s.bounds.size.y);r.transform.localScale=Vector3.one*scale;}
        public void SetMode(Department mode)
        {
            if(!initialized)return;var previous=Mode;Mode=(Department)Mathf.Clamp((int)mode,0,4);option=0;hasStroke=false;held?.Hide();
            if(Mode==Department.Wash){
                if(dirt==null){dirt=new BrightPlayPaint(body,mask,2,paint);sponge=new BrightPlaySponge();}
                if(previous!=Mode&&DirtPixels==0){dirt.SeedDirt();initialDirt=DirtPixels;}
                dirt.SetVisible(true);
            }else dirt?.SetVisible(false);
            bool paintMode=Mode==Department.Paint;paintRack.enabled=check.enabled=paintMode;foreach(var sw in swatches)sw.enabled=paintMode;
            for(int i=0;i<4;i++){var sr=tray[i];sr.transform.localPosition=toolPositions[i];sr.transform.localScale=toolScales[i];sr.color=Color.white;
                if(Mode==Department.Paint){sr.sprite=originalTools[i];sr.enabled=true;continue;}
                if(Mode==Department.Wash){sr.enabled=i==0;if(i==0){Fit(sr,sponge.Sprite,1.45f,1.05f);sr.transform.position+=transform.TransformPoint(new Vector3(0,-3.72f,0))-sr.bounds.center;}continue;}
                var a=Mode==Department.Wheels?wheels:Mode==Department.Stickers?decals:upgrades;sr.enabled=i<a.Length;if(!sr.enabled)continue;
                Fit(sr,a[i],1.25f,1.25f);float x=a.Length==2?(i==0?-1.5f:1.5f):(i-1.5f)*2.45f;sr.transform.position+=transform.TransformPoint(new Vector3(x,-3.72f,0))-sr.bounds.center;}
            Highlight();
        }
        void Highlight(){for(int i=0;i<4;i++)if(tray[i].enabled)tray[i].color=(Mode==Department.Paint?i==tool:i==option)?Color.white:new Color(1,1,1,.82f);}
        public void SelectColor(int i){if(!initialized||i<0||i>=Palette.Length)return;color=i;SetMode(Department.Paint);check.transform.localPosition=swatches[i].transform.localPosition+checkOffset;}
        public void SelectTool(int i){if(!initialized||i<0||i>2)return;tool=i;SetMode(Department.Paint);}
        public bool PaintStroke(Vector3 from,Vector3 to){if(!initialized||Mode!=Department.Paint||!Finite(from)||!Finite(to))return false;bool changed=paint.Stroke(from,to,Palette[color],tool);if(changed)feedback.Emit(to,Palette[color],0);return changed;}
        public bool ApplySelectedColor(){if(!initialized||Mode!=Department.Paint)return false;bool changed=paint.ApplyCoat(Palette[color],tool);if(changed)feedback.Emit(body.bounds.center,Palette[color],0);return changed;}
        public bool PaintMaskIntegrity()=>initialized&&paint.Integrity();
        public Vector3 PaintPixelWorld(int x,int y)=>paint.WorldPixel(x,y);
        public void FlushPaint(){paint?.Flush();dirt?.Flush();}
        public bool WashStroke(Vector3 from,Vector3 to)
        {
            if(!initialized||Mode!=Department.Wash||dirt==null||DirtPixels==0||!Finite(from)||!Finite(to))return false;
            if(!dirt.Scrub(from,to))return false;
            feedback.Emit(to,new Color32(180,239,255,255),0);
            if(DirtPixels<=Mathf.Max(1,initialDirt/50)){dirt.Clear();motion.React();feedback.Emit(to,new Color32(238,252,255,255),3);}
            return true;
        }
        public void ReplaceWheels(int i){if(!initialized||i<0||i>=wheels.Length)return;WheelIndex=i;Fit(rear,wheels[i],originalRear.bounds.size.x,originalRear.bounds.size.y);Fit(front,wheels[i],originalFront.bounds.size.x,originalFront.bounds.size.y);motion.SetWheelSpeed(135);motion.React();spin=.7f;feedback.Emit(front.transform.position,Palette[3],1);}
        public void SetSticker(int i){if(!initialized||i<0||i>=decals.Length)return;StickerIndex=i;Fit(sticker,decals[i],.65f,.55f);sticker.enabled=true;motion.React();feedback.Emit(sticker.transform.position,Palette[2],2);}
        public void ToggleUpgrade(int i){if(!initialized||i<0||i>=upgrades.Length)return;var sr=i==0?rocket:spoiler;if(sr.enabled)sr.enabled=false;else{Fit(sr,upgrades[i],i==0?1.2f:1.4f,i==0?.9f:.65f);sr.enabled=true;}motion.React();feedback.Emit(sr.transform.position,Palette[5],3);}
        public void ResetGarage(){if(!initialized)return;CancelPointer();paint.Clear();dirt?.Clear();initialDirt=0;rear.sprite=originalRear;front.sprite=originalFront;rear.transform.localScale=rearScale;front.transform.localScale=frontScale;WheelIndex=StickerIndex=-1;sticker.enabled=rocket.enabled=spoiler.enabled=false;tool=0;SelectColor(4);spin=0;motion.ResetMotion();feedback.Clear();}
        static bool Finite(Vector3 p)=>!float.IsNaN(p.x)&&!float.IsInfinity(p.x)&&!float.IsNaN(p.y)&&!float.IsInfinity(p.y);
        bool OnVehicle(Vector3 p)=>Hit(body,p)||Hit(rear,p)||Hit(front,p)||Hit(roof,p)||Hit(glass,p);
        Vector3 SnapTarget(Vector3 p)
        {
            if(Mode==Department.Wheels)return (p-rear.bounds.center).sqrMagnitude<(p-front.bounds.center).sqrMagnitude?rear.bounds.center:front.bounds.center;
            return Mode==Department.Stickers?sticker.transform.position:(option==0?rocket.transform.position:spoiler.transform.position);
        }
        void ShowHeld(Vector3 p)
        {
            if(Mode==Department.Wash){held.Show(sponge.Sprite,p+new Vector3(.12f,.24f,0),1.15f,false);return;}
            if(Mode==Department.Paint){
                held.Show(originalTools[tool],p+new Vector3(.29f,.47f,0),.95f,false);
                return;
            }
            var choices=Mode==Department.Wheels?wheels:Mode==Department.Stickers?decals:upgrades;
            Vector3 target=SnapTarget(p);
            bool snap=(target-p).sqrMagnitude<1.15f*1.15f;
            float size=Mode==Department.Wheels?1.82f:Mode==Department.Stickers?.65f:option==0?1.2f:1.4f;
            held.Show(choices[option],snap?target:p+new Vector3(0,.28f,0),size,snap);
        }
        public void PointerDown(Vector3 p)
        {
            if(!initialized||!Finite(p))return;CancelPointer();
            if(Hit(home,p)){ResetGarage();return;}if(Hit(next,p)){SetMode((Department)(((int)Mode+1)%5));return;}
            for(int i=0;i<6;i++)if(Hit(swatches[i],p)){SelectColor(i);ApplySelectedColor();return;}
            pressed=true;
            for(int i=0;i<4;i++)if(Hit(tray[i],p)){
                if(Mode==Department.Paint){if(i==3){SetMode(Department.Wheels);pressed=false;return;}SelectTool(i);}
                else{option=i;Highlight();}
                ShowHeld(p);return;
            }
            PointerMove(p);
        }
        public void PointerMove(Vector3 p)
        {
            if(!pressed||!Finite(p))return;
            ShowHeld(p);
            if(Mode==Department.Wash){if(!paint.Contains(p)){hasStroke=false;return;}WashStroke(hasStroke?last:p,p);last=p;hasStroke=true;return;}
            if(Mode!=Department.Paint)return;
            if(!paint.Contains(p)){hasStroke=false;return;}
            if(hasStroke&&(last-p).sqrMagnitude<.000025f&&tool!=2)return;
            PaintStroke(hasStroke?last:p,p);last=p;hasStroke=true;
        }
        public void PointerUp(Vector3 p)
        {
            if(!pressed)return;
            if(!Finite(p)){CancelPointer();return;}
            if(Mode==Department.Paint||Mode==Department.Wash)PointerMove(p);
            else if(OnVehicle(p)||(SnapTarget(p)-p).sqrMagnitude<1.15f*1.15f){
                if(Mode==Department.Wheels)ReplaceWheels(option);
                else if(Mode==Department.Stickers)SetSticker(option);
                else ToggleUpgrade(option);
            }
            CancelPointer();FlushPaint();
        }
        public void CancelPointer(){pressed=hasStroke=false;finger=-1;held?.Hide();}
        public void AdvanceFeedback(float dt){if(!initialized||float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0)return;feedback.Advance(dt);if(paint.AdvanceCoat(dt)){motion.React();feedback.Emit(body.bounds.center,Palette[color],3);}if(spin>0){spin=Mathf.Max(0,spin-Mathf.Min(dt,.1f));if(spin==0)motion.SetWheelSpeed(0);}}
        bool World(Vector2 screen,out Vector3 world){world=default;if(!view||!view.pixelRect.Contains(screen))return false;world=view.ScreenToWorldPoint(new Vector3(screen.x,screen.y,-view.transform.position.z));return true;}
        void Update()
        {
            if(!initialized)return;if(!view)view=Camera.main;
            if(view&&Screen.height>0){float a=(float)Screen.width/Screen.height;if(!Mathf.Approximately(a,lastAspect)){lastAspect=a;float t=16f/9f;view.rect=a>t?new Rect((1-t/a)*.5f,0,t/a,1):new Rect(0,(1-a/t)*.5f,1,a/t);view.aspect=t;}}
#if ENABLE_LEGACY_INPUT_MANAGER
            if(Input.touchCount>0){touchSequence=true;bool found=false;for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);
                if(finger<0&&t.phase==TouchPhase.Began){if(World(t.position,out var p)){PointerDown(p);finger=t.fingerId;}found=true;break;}
                if(t.fingerId!=finger)continue;found=true;bool inside=World(t.position,out var w);
                if(t.phase==TouchPhase.Canceled)CancelPointer();else if(t.phase==TouchPhase.Ended){if(inside)PointerUp(w);else CancelPointer();}else if(inside)PointerMove(w);else hasStroke=false;break;}
                if(!found&&finger>=0)CancelPointer();
            }else if(touchSequence){CancelPointer();if(!Input.GetMouseButton(0))touchSequence=false;}else{if(finger>=0)CancelPointer();if(Input.GetMouseButtonDown(0)){if(World(Input.mousePosition,out var p))PointerDown(p);}else if(Input.GetMouseButton(0)){if(World(Input.mousePosition,out var p))PointerMove(p);else hasStroke=false;}else if(Input.GetMouseButtonUp(0)){if(World(Input.mousePosition,out var p))PointerUp(p);else CancelPointer();}}
#endif
            FlushPaint();AdvanceFeedback(Time.unscaledDeltaTime);
        }
    }
}
