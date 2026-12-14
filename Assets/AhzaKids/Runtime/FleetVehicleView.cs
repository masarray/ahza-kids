using System;
using UnityEngine;

namespace AhzaKids
{
    // Registration is defined in image pixels, top-left origin. Runtime local origin = ground center.
    [DisallowMultipleComponent]
    public sealed class FleetVehicleView : MonoBehaviour
    {
        [Serializable] sealed class Catalog { public int schema,width,height,ppu,axleY,groundY,wheelRadius; public Vehicle[] vehicles; }
        [Serializable] sealed class Vehicle { public string id,name,openWindow; public int rearX,frontX,wheelRadius,bodyLift; public float driverWidth; public Vector2 seat,roof,decal,boost; }
        [Serializable] sealed class FitCatalog { public int schema; public VehicleFit[] vehicles; }
        [Serializable] sealed class VehicleFit { public string id;public int wheelRadius,rearX,frontX,axleY;public float driverWidth;public Vector2 seat;public float sill;public Vector4 window; }
        FitCatalog fitCatalog;
        VehicleFit Fit=>index>=0&&CgiMaterialsActive?fitCatalog.vehicles[index]:null;
        sealed class Art { public Sprite body,mask,shade,glass,trim,open,serviceRed,serviceBlue; public bool painted,premium,cgi; public Color32 coat; }
        const string ResourceRoot="AhzaFleet/",PremiumRoot="AhzaWorldV2/VehicleV3/",CgiRoot="AhzaWorldV2/VehicleV5/";
        // Ground shadows (-6/-5), unsprung wheel assembly (-4/-3/-2), then sprung exterior.
        // The real alpha-cut fenders occlude the tire during compression.
        public const int WheelOrder=-4,WheelReflectionOrder=-3;
        public const float SuspensionTravel=.27f,CompressionTravel=.43f,RelativePitchLimit=3.2f,RegistrationTravelLimit=.61f;
        Catalog catalog,cgiCatalog; Art[] assets; Sprite wheel,monsterWheel;
        SpriteRenderer body,shade,glass,trim,rear,front,openWindow,rearShine,frontShine;
        Sprite wheelShine;
        // The V6 pack is admitted atomically; missing/invalid art retains the complete previous wheel family.
        static readonly string[] CgiWheelKeys={"wheel-road","wheel-monster","joy-wheel-sport","joy-wheel-offroad","joy-wheel-candy","joy-wheel-star","wheel-studio-turbo","wheel-studio-rally","wheel-studio-mesh","wheel-studio-trail","wheel-studio-aero","wheel-studio-royal"};
        static readonly float[] CgiRims={0.355f,0.255f,0.371f,0.288f,0.354f,0.365f,0.365f,0.357f,0.373f,0.303f,0.357f,0.366f};
        static readonly float[] CgiDiameters={244f,244f,245f,244f,247f,245f,244f,244f,244f,246f,243f,242f};
        Sprite[] cgiWheels;
        public bool CgiWheelActive=>cgiWheels!=null&&rear&&Array.IndexOf(cgiWheels,rear.sprite)>=0;
        public Sprite WheelArt(string key,Sprite fallback)
        {
            int i=Array.IndexOf(CgiWheelKeys,key);
            return cgiWheels!=null&&i>=0?cgiWheels[i]:fallback;
        }
        void LoadCgiWheels()
        {
            var candidate=new Sprite[CgiWheelKeys.Length];
            for(int i=0;i<candidate.Length;i++){
                candidate[i]=Resources.Load<Sprite>("AhzaWorldV2/WheelV6/"+CgiWheelKeys[i]);
                if(!Registered(candidate[i],256,256,100))return;
            }
            cgiWheels=candidate;
        }
        SpriteRenderer chassisShadow,rearContact,frontContact;
        public bool PremiumMaterialsActive=>index>=0&&assets[index].premium;
        public bool CgiMaterialsActive=>index>=0&&assets[index].cgi;
        public bool PremiumGroundShadowActive=>chassisShadow&&rearContact&&frontContact;
        Material wheelMaterial;MaterialPropertyBlock wheelProps;float wheelDegrees,rimRadius=.3125f,wheelDirt,wheelSnow;
        public float WheelDirt=>wheelDirt;
        // Dirt is derived from the canonical surface load. Do not discard small transitions:
        // an epsilon cache can retain a nonzero shader value forever after the final rinse.
        public void SetWheelDirt(float load,float snow=0)
        {
            float next=Mathf.Clamp01(load*1.45f),nextSnow=next==0?0:Mathf.Clamp01(snow);
            if(next==wheelDirt&&nextSnow==wheelSnow)return;
            wheelDirt=next;wheelSnow=nextSnow;
            ApplyWheelSurface();
        }
        public bool WheelMaterialSeparated=>wheelMaterial&&rear.sharedMaterial==wheelMaterial&&front.sharedMaterial==wheelMaterial;
        public string WheelStyleId=>rear&&rear.sprite?rear.sprite.name:"";
        public bool WheelShineStationary=>rearShine&&frontShine&&rearShine.enabled&&frontShine.enabled&&rearShine.transform.localRotation==Quaternion.identity&&frontShine.transform.localRotation==Quaternion.identity&&rearShine.transform.localPosition==rear.transform.localPosition&&frontShine.transform.localPosition==front.transform.localPosition;
        int index=-1;
        public int Count=>catalog?.vehicles?.Length??0;
        public int SelectedIndex=>index;
        public string SelectedId=>index<0?"":catalog.vehicles[index].id;
        public string SelectedName=>index<0?"":catalog.vehicles[index].name;
        public string VehicleIdAt(int i)=>catalog!=null&&i>=0&&i<Count?catalog.vehicles[i].id:"";
        public SpriteRenderer Body=>body;
        float SourceWheelRadius=>index<0?.75f:(catalog.vehicles[index].wheelRadius>0?catalog.vehicles[index].wheelRadius:catalog.wheelRadius)/100f;
        public float WheelRadius=>Fit!=null?Fit.wheelRadius/100f:SourceWheelRadius;
        public float BodyLift=>index<0?0:catalog.vehicles[index].bodyLift/100f;
        // Fit stores independently measured source-image axle position. Keep the
        // unsprung tire on the ground and translate only the sprung exterior.
        public float SourceAxleY=>Fit!=null&&Fit.axleY>0?Fit.axleY:catalog.groundY+BodyLift*catalog.ppu-SourceWheelRadius*catalog.ppu;
        float RegistrationLift=>WheelRadius+(SourceAxleY-catalog.groundY)/catalog.ppu;
        public Rect DriverAperture { get { var f=Fit;if(f==null)return new Rect();var w=f.window;return Rect.MinMaxRect((w.x-catalog.width*.5f)/100f,(catalog.height*.5f-w.w)/100f,(w.z-catalog.width*.5f)/100f,(catalog.height*.5f-w.y)/100f); } }
        public float RearAxleX=>index<0?0:((Fit!=null&&Fit.axleY>0?Fit.rearX:catalog.vehicles[index].rearX)-catalog.width*.5f)/catalog.ppu;
        public float FrontAxleX=>index<0?0:((Fit!=null&&Fit.axleY>0?Fit.frontX:catalog.vehicles[index].frontX)-catalog.width*.5f)/catalog.ppu;
        public Vector3 BodyRestPosition=>catalog==null?Vector3.zero:Point(new Vector2(catalog.width*.5f,catalog.height*.5f))+Vector3.up*RegistrationLift;
        public Sprite PaintMask=>index<0?null:assets[index].mask;
        public Sprite[] CareSurfaces=>index<0?null:new[]{assets[index].body,assets[index].glass,assets[index].trim,assets[index].open};
        public bool HasServiceLight=>index>=0&&assets[index].serviceRed&&assets[index].serviceBlue;
        public bool ServiceLightBlue=>HasServiceLight&&trim.sprite==assets[index].serviceBlue;
        public void SetServicePhase(bool blue)
        {
            if(!HasServiceLight)return;var a=assets[index];var target=blue?a.serviceBlue:a.serviceRed;
            if(trim.sprite!=target)trim.sprite=target;
        }
        public Sprite DefaultWheel=>SelectedId=="monster"?monsterWheel:wheel;
        public float DriverWidth=>Fit!=null?Fit.driverWidth/100f:index<0?.7f:catalog.vehicles[index].driverWidth/100f;
        public bool CabinOpen=>index>=0&&(openWindow.enabled||string.IsNullOrEmpty(catalog.vehicles[index].openWindow));
        public void SetWheelStyle(Sprite sprite)
        {
            if(!rear||!front)return;sprite=sprite?sprite:DefaultWheel;rear.sprite=front.sprite=sprite;
            int cgiIndex=cgiWheels==null?-1:Array.IndexOf(cgiWheels,sprite);
            rimRadius=cgiIndex>=0?CgiRims[cgiIndex]:sprite==wheel?.3125f:(sprite==monsterWheel||sprite.name=="joy-wheel-offroad")?.3367f:sprite.name.StartsWith("wheel-studio-",StringComparison.Ordinal)?.3516f:.3533f;ApplyWheelSurface();
            float scale=cgiIndex>=0?2*WheelRadius/(CgiDiameters[cgiIndex]*.01f):sprite==wheel&&Mathf.Approximately(WheelRadius,.75f)?1f:(2*WheelRadius*(sprite==monsterWheel?1.014f:1f))/Mathf.Max(.01f,sprite.bounds.size.x);
            rear.transform.localScale=front.transform.localScale=Vector3.one*scale;
            // World-facing reflection is a sibling, not a child of the spinning rim.
            float shineScale=2*WheelRadius/Mathf.Max(.01f,wheelShine.bounds.size.x);
            rearShine.transform.localScale=frontShine.transform.localScale=Vector3.one*shineScale;
            rearShine.color=frontShine.color=new Color(1,1,1,cgiIndex>=0?.22f:1f);
            rearShine.enabled=frontShine.enabled=true;
        }
        public static float AxleBodyPitch(float span,float axleDelta,float springDelta)
        {
            float delta=Mathf.Clamp(axleDelta,-span*.95f,span*.95f);
            float width=Mathf.Sqrt(Mathf.Max(.0001f,span*span-delta*delta));
            return Mathf.Atan2(delta+springDelta,width)*Mathf.Rad2Deg;
        }
        // Legacy/static presentation entry (garage pulse and existing preview tests).
        public void SetSuspension(float rearLift,float frontLift,float bodyLift,float pitch,float rearGround=float.NaN,float frontGround=float.NaN,float droop=0)
        {
            if(index<0)return;
            float span=FrontAxleX-RearAxleX,mean=(rearLift+frontLift)*.5f;
            float axlePitch=AxleBodyPitch(span,frontLift-rearLift,0);
            float relativePitch=Mathf.Clamp(pitch-axlePitch,-RelativePitchLimit,RelativePitchLimit);
            float heave=Mathf.Clamp(bodyLift-mean,-CompressionTravel,SuspensionTravel)+Mathf.Clamp(droop,0,.36f);
            PoseSuspension(rearLift,frontLift,heave,axlePitch+relativePitch,rearGround,frontGround);
        }
        // Ride renderer: local spring travel has already been resolved independently.
        // Derive the rigid chassis pose from both sprung endpoints; no global pitch clamp
        // or second droop animation may override independent front/rear compression.
        public void SetAxleSuspension(float rearLift,float frontLift,float rearSpring,float frontSpring,float rearGround,float frontGround)
        {
            if(index<0)return;
            rearSpring=Mathf.Clamp(rearSpring,-CompressionTravel,SuspensionTravel);
            frontSpring=Mathf.Clamp(frontSpring,-CompressionTravel,SuspensionTravel);
            float angle=AxleBodyPitch(FrontAxleX-RearAxleX,frontLift-rearLift,frontSpring-rearSpring);
            PoseSuspension(rearLift,frontLift,(rearSpring+frontSpring)*.5f,angle,rearGround,frontGround);
        }
        void PoseSuspension(float rearLift,float frontLift,float heave,float pitch,float rearGround,float frontGround)
        {
            // Preserve wheelbase and ground-contact registration independently of the chassis.
            float span=FrontAxleX-RearAxleX,midX=(FrontAxleX+RearAxleX)*.5f;
            float mean=(rearLift+frontLift)*.5f;
            float delta=Mathf.Clamp(frontLift-rearLift,-span*.95f,span*.95f);
            float halfX=.5f*Mathf.Sqrt(Mathf.Max(0,span*span-delta*delta));
            var restPivot=new Vector3(midX,WheelRadius,0);
            var axlePivot=restPivot+Vector3.up*mean;
            rear.transform.localPosition=axlePivot+new Vector3(-halfX,-delta*.5f,0);
            front.transform.localPosition=axlePivot+new Vector3(halfX,delta*.5f,0);
            rearShine.transform.localPosition=rear.transform.localPosition;frontShine.transform.localPosition=front.transform.localPosition;
            var q=Quaternion.Euler(0,0,pitch);
            var center=axlePivot+Vector3.up*heave+q*(BodyRestPosition-restPivot);
            body.transform.localPosition=shade.transform.localPosition=glass.transform.localPosition=trim.transform.localPosition=center;
            body.transform.localRotation=shade.transform.localRotation=glass.transform.localRotation=trim.transform.localRotation=q;
            UpdateGroundShadows(float.IsNaN(rearGround)?rearLift:rearGround,float.IsNaN(frontGround)?frontLift:frontGround);
        }
        // Maximum wheel-centre displacement from the registered rest fender socket in body coordinates.
        public float SuspensionRegistrationError {
            get {
                if(index<0)return 0;
                var inv=Quaternion.Inverse(body.transform.localRotation);
                var rearSocket=new Vector3(RearAxleX,WheelRadius,0)-BodyRestPosition;
                var frontSocket=new Vector3(FrontAxleX,WheelRadius,0)-BodyRestPosition;
                return Mathf.Max((inv*(rear.transform.localPosition-body.transform.localPosition)-rearSocket).magnitude,(inv*(front.transform.localPosition-body.transform.localPosition)-frontSocket).magnitude);
            }
        }
        public Transform RearWheel=>rear?rear.transform:null;
        public Transform FrontWheel=>front?front.transform:null;
        public Vector3 Seat=>index<0?Vector3.zero:Point(Fit!=null?Fit.seat:catalog.vehicles[index].seat)+Vector3.up*RegistrationLift;
        // Source-pixel hood/front fascia anchors measured from each V5 body alpha.
        static readonly Vector2[] HornPixels={new Vector2(718,106),new Vector2(736,107),new Vector2(726,133),new Vector2(733,105),new Vector2(726,134),new Vector2(721,120),new Vector2(805,54),new Vector2(822,108),new Vector2(748,123),new Vector2(713,132)};
        public Vector3 HornWorldPosition {
            get {
                if(index<0)return transform.position;
                var socket=CgiMaterialsActive?Point(HornPixels[index])+Vector3.up*RegistrationLift:new Vector3(Mathf.Max(FrontAxleX+.45f,Seat.x+.75f),Seat.y+.1f,0);
                return body.transform.TransformPoint(socket-BodyRestPosition);
            }
        }
        public Vector3 RoofSocket=>index<0?Vector3.zero:Point(catalog.vehicles[index].roof)+Vector3.up*RegistrationLift;
        public Vector3 DecalSocket=>index<0?Vector3.zero:Point(catalog.vehicles[index].decal)+Vector3.up*RegistrationLift;
        public Vector3 BoostSocket=>index<0?Vector3.zero:Point(catalog.vehicles[index].boost)+Vector3.up*RegistrationLift;
        Vector3 Point(Vector2 px)=>new Vector3((px.x-catalog.width*.5f)/catalog.ppu,(catalog.groundY-px.y)/catalog.ppu,0);
        SpriteRenderer Layer(string name,int order)
        {
            var n=new GameObject(name);n.transform.SetParent(transform,false);
            var sr=n.AddComponent<SpriteRenderer>();sr.sortingOrder=order;return sr;
        }
        static bool Registered(Sprite s,int w,int h,int ppu)=>s&&s.rect.size==new Vector2(w,h)&&s.pivot==new Vector2(w*.5f,h*.5f)&&Mathf.Approximately(s.pixelsPerUnit,ppu);
        static Sprite Premium(string key,int w=900,int h=400)
        {
            var sprite=Resources.Load<Sprite>(PremiumRoot+key);
            return Registered(sprite,w,h,100)?sprite:null;
        }
        void InitializeShadows(Sprite art)
        {
            if(!art)return;
            var group=new GameObject("Ground contact shadows");group.transform.SetParent(transform,false);
            SpriteRenderer Make(string name,int order){
                var n=new GameObject(name);n.transform.SetParent(group.transform,false);
                var sr=n.AddComponent<SpriteRenderer>();sr.sprite=art;sr.sortingOrder=order;return sr;
            }
            chassisShadow=Make("Chassis penumbra",-6);rearContact=Make("Rear contact",-5);frontContact=Make("Front contact",-5);
        }
        void UpdateGroundShadows(float rearGround,float frontGround)
        {
            if(!PremiumGroundShadowActive)return;
            float rGap=Mathf.Max(0,rear.transform.localPosition.y-WheelRadius-rearGround);
            float fGap=Mathf.Max(0,front.transform.localPosition.y-WheelRadius-frontGround);
            float gap=(rGap+fGap)*.5f;
            float span=FrontAxleX-RearAxleX;
            PoseShadow(chassisShadow,(rear.transform.localPosition.x+front.transform.localPosition.x)*.5f,(rearGround+frontGround)*.5f,span+2*WheelRadius+.3f,.40f+.20f*gap,.48f*Mathf.Exp(-gap*.95f));
            chassisShadow.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(frontGround-rearGround,span)*Mathf.Rad2Deg);
            PoseShadow(rearContact,rear.transform.localPosition.x,rearGround,WheelRadius*1.65f+.25f*rGap,.16f+.10f*rGap,.76f*Mathf.Exp(-rGap*3.5f));
            PoseShadow(frontContact,front.transform.localPosition.x,frontGround,WheelRadius*1.65f+.25f*fGap,.16f+.10f*fGap,.76f*Mathf.Exp(-fGap*3.5f));
        }
        static void PoseShadow(SpriteRenderer sr,float x,float y,float width,float height,float alpha)
        {
            sr.transform.localPosition=new Vector3(x,y+.015f,0);
            sr.transform.localScale=new Vector3(width/sr.sprite.bounds.size.x,height/sr.sprite.bounds.size.y,1);
            sr.color=new Color(1,1,1,alpha);
        }
        public bool Initialize()
        {
            if(catalog!=null)return index>=0||Select(0);
            var json=Resources.Load<TextAsset>(ResourceRoot+"catalog");if(!json)return false;
            var c=JsonUtility.FromJson<Catalog>(json.text);
            if(c==null||c.schema!=1||c.ppu!=100||c.width!=900||c.height!=400||c.vehicles==null||c.vehicles.Length==0)return false;
            var w=Premium("wheel-road",160,160);if(!w)w=Resources.Load<Sprite>(ResourceRoot+"wheel");if(!Registered(w,160,160,c.ppu))return false;
            monsterWheel=Premium("wheel-monster",300,300);if(!monsterWheel)monsterWheel=Resources.Load<Sprite>("AhzaWorldV2/joy-monster-wheel");if(!Registered(monsterWheel,300,300,c.ppu))return false;
            wheelShine=Resources.Load<Sprite>("AhzaWorldV2/wheel-studio-shine");if(!Registered(wheelShine,256,256,c.ppu))return false;
            LoadCgiWheels();catalog=c;wheel=WheelArt("wheel-road",w);monsterWheel=WheelArt("wheel-monster",monsterWheel);assets=new Art[Count];
            var fitJson=Resources.Load<TextAsset>(CgiRoot+"fit-v11");if(!fitJson)return false;
            fitCatalog=JsonUtility.FromJson<FitCatalog>(fitJson.text);
            if(fitCatalog==null||fitCatalog.schema!=1||fitCatalog.vehicles==null||fitCatalog.vehicles.Length!=Count)return false;
            for(int i=0;i<Count;i++){var f=fitCatalog.vehicles[i];if(f==null||f.id!=c.vehicles[i].id||f.wheelRadius<60||f.wheelRadius>112||f.driverWidth<45||f.driverWidth>1.55f*(f.window.w-f.window.y)||f.window.x<0||f.window.y<0||f.window.z>c.width||f.window.w>c.height||f.window.z-f.window.x<60||f.window.w-f.window.y<35||f.seat.x<f.window.x||f.seat.x>f.window.z||f.seat.y<f.window.y||f.seat.y>f.window.w||f.sill<=f.seat.y||f.sill>f.window.w||(f.axleY!=0&&(f.axleY<220||f.axleY>340||f.rearX<0||f.frontX>=c.width||f.frontX-f.rearX<350||f.frontX-f.rearX>550)))return false;}
            var cgiJson=Resources.Load<TextAsset>(CgiRoot+"catalog");
            if(cgiJson){var candidate=JsonUtility.FromJson<Catalog>(cgiJson.text);if(candidate!=null&&candidate.schema==c.schema&&candidate.width==c.width&&candidate.height==c.height&&candidate.ppu==c.ppu&&candidate.axleY==c.axleY&&candidate.groundY==c.groundY&&candidate.vehicles!=null&&candidate.vehicles.Length==Count)cgiCatalog=candidate;}InitializeShadows(Premium("contact-shadow",512,96));
            body=Layer("Body",0);shade=Layer("Shading",1);glass=Layer("Glass",4);trim=Layer("Trim",7);
            openWindow=new GameObject("Open front window").AddComponent<SpriteRenderer>();openWindow.transform.SetParent(glass.transform,false);openWindow.sortingOrder=5;
            rear=Layer("RearWheel",WheelOrder);front=Layer("FrontWheel",WheelOrder);var wheelShader=Resources.Load<Shader>("AhzaWorldV2/WheelSurface");if(!wheelShader||!wheelShader.isSupported)return false;wheelMaterial=new Material(wheelShader){name="Stationary tire and rotating rim"};wheelProps=new MaterialPropertyBlock();rear.sharedMaterial=front.sharedMaterial=wheelMaterial;
            rearShine=Layer("Rear wheel fixed reflection",WheelReflectionOrder);frontShine=Layer("Front wheel fixed reflection",WheelReflectionOrder);rearShine.sprite=frontShine.sprite=wheelShine;
            Vector3 center=Point(new Vector2(c.width*.5f,c.height*.5f));
            body.transform.localPosition=shade.transform.localPosition=glass.transform.localPosition=trim.transform.localPosition=center;
            rear.sprite=front.sprite=wheel;return Select(0);
        }
        Art LoadCgi(int i)
        {
            if(cgiCatalog==null)return null;
            var old=catalog.vehicles[i];var v=cgiCatalog.vehicles[i];
            if(v==null||v.id!=old.id||v.rearX<0||v.frontX>=catalog.width||v.frontX-v.rearX<350||v.frontX-v.rearX>550||v.driverWidth<=50||v.driverWidth>120||v.bodyLift!=old.bodyLift||v.wheelRadius<60||v.wheelRadius>120)return null;
            foreach(var point in new[]{v.seat,v.roof,v.decal,v.boost})if(point.x<0||point.x>=catalog.width||point.y<0||point.y>=catalog.height)return null;
            string p=CgiRoot+v.id+"/";
            Sprite LayerArt(string key){var sp=Resources.Load<Sprite>(p+key);return Registered(sp,catalog.width,catalog.height,catalog.ppu)?sp:null;}
            var a=new Art{body=LayerArt("body"),mask=LayerArt("paint-mask"),shade=LayerArt("coat"),glass=LayerArt("glass"),trim=LayerArt("trim")};
            if(!a.body||!a.mask||!a.shade||!a.glass||!a.trim)return null;
            if(v.id=="police"||v.id=="ambulance"||v.id=="fire"){
                // Side-on view sees one compact lens, not both ends of a transverse bar.
                // Both phases use exactly the same silhouette, all other trim pixels are unchanged.
                a.serviceRed=LayerArt("compact-trim-red");a.serviceBlue=LayerArt("compact-trim-blue");
                if(!a.serviceRed||!a.serviceBlue)return null;
                a.trim=a.serviceRed;
                if(v.id=="fire"){
                    // Remove the redundant fixed rear roof lens, retaining its mount and ladder.
                    a.body=LayerArt("compact-body");a.mask=LayerArt("compact-paint-mask");a.shade=LayerArt("compact-coat");
                    if(!a.body||!a.mask||!a.shade)return null;
                }
            }
            // Commit registration and all material layers together. A missing layer
            // retains the original V3 rig, never mixes sockets from different bodies.
            a.premium=a.cgi=true;catalog.vehicles[i]=v;return a;
        }
        Art Load(int i)
        {
            if(assets[i]!=null)return assets[i];
            var reconstructed=LoadCgi(i);if(reconstructed!=null){assets[i]=reconstructed;return reconstructed;}
            var id=catalog.vehicles[i].id;var window=catalog.vehicles[i].openWindow;
            string p=ResourceRoot+id+"/";
            var a=new Art{body=Resources.Load<Sprite>(p+"body"),mask=Resources.Load<Sprite>(p+"paint-mask")};
            if(!Registered(a.body,catalog.width,catalog.height,catalog.ppu)||!Registered(a.mask,catalog.width,catalog.height,catalog.ppu))return null;
            bool service=id=="police"||id=="ambulance"||id=="fire";
            a.shade=Premium(id+"-coat");a.glass=Premium(id+"-glass");
            if(service){a.serviceRed=Premium("service-"+id+"-red");a.serviceBlue=Premium("service-"+id+"-blue");a.trim=a.serviceRed;}
            else a.trim=Premium(id+"-trim");
            if(!string.IsNullOrEmpty(window))a.open=Premium(window);
            a.premium=a.shade&&a.glass&&a.trim&&(!service||a.serviceBlue)&&(string.IsNullOrEmpty(window)||a.open);
            // Keep the original registered material pack as one coherent fallback.
            if(!a.premium){
                a.shade=Resources.Load<Sprite>(p+"shading");a.glass=Resources.Load<Sprite>(p+"glass");a.trim=Resources.Load<Sprite>(p+"trim");
                if(service){a.serviceRed=Resources.Load<Sprite>("AhzaWorldV2/service-"+id+"-red");a.serviceBlue=Resources.Load<Sprite>("AhzaWorldV2/service-"+id+"-blue");if(!Registered(a.serviceRed,900,400,100)||!Registered(a.serviceBlue,900,400,100))return null;}
                if(!string.IsNullOrEmpty(window)){a.open=Resources.Load<Sprite>("AhzaWorldV2/"+window);if(!Registered(a.open,900,400,100))return null;}
            }
            foreach(var sprite in new[]{a.shade,a.glass,a.trim})if(!Registered(sprite,900,400,100))return null;
            assets[i]=a;return a;
        }
        public bool Select(int i)
        {
            if(catalog==null||i<0||i>=Count)return false;
            var a=Load(i);if(a==null)return false; // validate entire new car before replacing current car
            var v=catalog.vehicles[i];index=i;
            body.sprite=a.painted?a.mask:a.body;body.color=a.painted?(Color)a.coat:Color.white;
            shade.sprite=a.shade;glass.sprite=a.glass;trim.sprite=a.serviceRed?a.serviceRed:a.trim;openWindow.sprite=a.open;openWindow.enabled=a.open!=null;
            rear.transform.localPosition=new Vector3(RearAxleX,WheelRadius,0);
            front.transform.localPosition=new Vector3(FrontAxleX,WheelRadius,0);
            SetWheelStyle(DefaultWheel);SetSuspension(0,0,0,0);SetWheelAngle(0);return true;
        }
        public bool Cycle(int direction)=>Count>0&&Select((index+(direction<0?-1:1)+Count)%Count);
        public void SetPaint(Color32 color)
        {
            if(index<0)return;var a=assets[index];color.a=255;a.coat=color;a.painted=true;body.sprite=a.mask;body.color=color;
        }
        public void ClearPaint(){if(index<0)return;var a=assets[index];a.painted=false;body.sprite=a.body;body.color=Color.white;}
        void ApplyWheelSurface(){if(wheelProps==null)return;wheelProps.Clear();wheelProps.SetFloat("_WheelAngle",wheelDegrees*Mathf.Deg2Rad);wheelProps.SetFloat("_RimRadius",rimRadius);wheelProps.SetFloat("_WheelDirt",wheelDirt);wheelProps.SetFloat("_WheelSnow",wheelSnow);rear.SetPropertyBlock(wheelProps);front.SetPropertyBlock(wheelProps);}
        void OnDestroy(){BrightPlayPaint.Release(wheelMaterial);}
        public void SetWheelAngle(float degrees)
        {
            if(!rear||!front||float.IsNaN(degrees)||float.IsInfinity(degrees))return;
            var q=Quaternion.Euler(0,0,degrees);rear.transform.localRotation=front.transform.localRotation=q;wheelDegrees=degrees;ApplyWheelSurface();
        }
    }
}
