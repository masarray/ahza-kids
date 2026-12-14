using UnityEngine;
namespace AhzaKids
{
    // One registered look ID owns both complete poses. No clothing or accessory
    // sprite is composited onto the actor at runtime.
    internal sealed class FleetLookArt
    {
        public const int Count=3;
        readonly Sprite[,,] poses=new Sprite[2,Count,2];
        readonly Sprite[,] kittenDefaultExpressions=new Sprite[2,3];
        readonly Sprite[,,] drivingExpressions=new Sprite[2,Count,4];
        public bool HasDrivingExpressions=>drivingExpressions[0,0,0]&&drivingExpressions[1,2,3];
        public bool HasExpressions=>kittenDefaultExpressions[0,0]&&kittenDefaultExpressions[1,0];
        public static FleetLookArt Load()
        {
            var atlas=new[]{Resources.Load<Sprite>("AhzaWorldV2/LookV9/kitten"),Resources.Load<Sprite>("AhzaWorldV2/LookV9/musang")};
            foreach(var a in atlas)if(!a||a.texture.width!=768||a.texture.height!=1152)return null;
            var art=new FleetLookArt();
            for(int c=0;c<2;c++)for(int i=0;i<Count;i++)for(int p=0;p<2;p++){
                var s=Sprite.Create(atlas[c].texture,new Rect(p*384,(2-i)*384,384,384),new Vector2(.5f,.5f),320,0,SpriteMeshType.FullRect);
                s.name="look-"+c+"-"+i+(p==0?"-standing":"-driving");art.poses[c,i,p]=s;
            }
            // Admit all six frames atomically; all other looks retain their original V9 neutral pose.
            var expressions=Resources.Load<Sprite>("AhzaWorldV2/LookV9/kitten-expressions");
            if(expressions&&expressions.texture.width==1152&&expressions.texture.height==768){
                for(int p=0;p<2;p++)for(int e=0;e<3;e++){
                    var s=Sprite.Create(expressions.texture,new Rect(e*384,(1-p)*384,384,384),new Vector2(.5f,.5f),320,0,SpriteMeshType.FullRect);
                    s.name="look-0-0"+(p==0?"-standing":"-driving")+(e==0?"":e==1?"-blink":"-smile");art.kittenDefaultExpressions[p,e]=s;
                }
            }
            var faces=new[]{Resources.Load<Sprite>("AhzaWorldV2/LookV9/driver-kitten-v11"),Resources.Load<Sprite>("AhzaWorldV2/LookV9/driver-musang-v11")};
            if(faces[0]&&faces[1]&&faces[0].texture.width==1280&&faces[1].texture.width==1280&&faces[0].texture.height==960&&faces[1].texture.height==960){
                string[] suffix={"","-blink","-laugh","-glance"};
                for(int c=0;c<2;c++)for(int i=0;i<Count;i++)for(int e=0;e<4;e++){
                    var sprite=Sprite.Create(faces[c].texture,new Rect(e*320,(2-i)*320,320,320),new Vector2(.5f,.5f),320f/1.2f,0,SpriteMeshType.FullRect);
                    sprite.name="look-"+c+"-"+i+"-driving"+suffix[e];art.drivingExpressions[c,i,e]=sprite;
                }
            }
            return art;
        }
        public Sprite Pose(int c,int i,int p,bool closed=false,bool happy=false,bool glance=false){
            if(p==1&&HasDrivingExpressions)return drivingExpressions[c,i,closed?1:happy?2:glance?3:0];
            return c==0&&i==0&&HasExpressions?kittenDefaultExpressions[p,closed?1:happy?2:0]:poses[c,i,p];
        }
        public Sprite Standing(int c,int i)=>Pose(c,i,0);
        public Sprite Driving(int c,int i)=>Pose(c,i,1);
        public bool Matches(Sprite s,int c,int i,int p){
            if(p==1&&HasDrivingExpressions){for(int e=0;e<4;e++)if(s==drivingExpressions[c,i,e])return true;return false;}
            if(s==Pose(c,i,p))return true;
            return c==0&&i==0&&HasExpressions&&(s==kittenDefaultExpressions[p,1]||s==kittenDefaultExpressions[p,2]);
        }
        public bool Blinking(Sprite s,int c,int i,int p)=>p==1&&HasDrivingExpressions?s==drivingExpressions[c,i,1]:c==0&&i==0&&HasExpressions&&s==kittenDefaultExpressions[p,1];
        public bool Laughing(Sprite s,int c,int i)=>HasDrivingExpressions&&s==drivingExpressions[c,i,2];
        public bool Glancing(Sprite s,int c,int i)=>HasDrivingExpressions&&s==drivingExpressions[c,i,3];
        public void Dispose(){foreach(var s in poses)BrightPlayPaint.Release(s);foreach(var s in kittenDefaultExpressions)BrightPlayPaint.Release(s);foreach(var s in drivingExpressions)BrightPlayPaint.Release(s);}
    }
    // Bounded action envelope. This changes presentation only, never a vehicle's physical pose.
    internal struct FleetPoseResponse
    {
        const float Duration=.58f;
        float remaining;
        public bool Active=>remaining>0;
        public bool Trigger(){if(remaining>.14f)return false;remaining=Duration;return true;}
        public void Reset(){remaining=0;}
        public float Advance(float dt){
            remaining=Mathf.Max(0,remaining-dt);
            if(remaining<=0)return 0;
            float t=1-remaining/Duration;
            // Small anticipation followed by an expressive lift and smooth settle.
            return t<.16f?-.18f*Mathf.Sin(Mathf.PI*t/.16f):Mathf.Sin(Mathf.PI*(t-.16f)/.84f);
        }
    }
    internal sealed class FleetDriverMotion
    {
        readonly Transform root;
        readonly SpriteRenderer actor,arm;
        readonly Sprite kittenArm,foxArm;
        Vector3 grip;Vector2 armShoulder,armGrip;float driverWidth;
        public float GripReachRatio{get;private set;}
        public float ArmAspectRatio=>arm.enabled?arm.transform.localScale.x/Mathf.Max(.001f,arm.transform.localScale.y):1f;
        readonly FleetLookArt art;
        readonly SpriteMask cabinMask;
        readonly Sprite maskSprite;
        readonly Transform cabinParent;
        Rect aperture;
        int character,look;
        FleetPoseResponse reaction;
        float lean,lift;
        public bool Reacting=>reaction.Active;
        public bool React()=>reaction.Trigger();
        public bool CabinMasked=>cabinMask.enabled&&actor.maskInteraction==SpriteMaskInteraction.VisibleInsideMask&&actor.sortingOrder==-1;
        public bool Hit(Vector3 p)=>root.gameObject.activeInHierarchy&&actor.enabled&&actor.bounds.Contains(p)&&(!CabinMasked||aperture.Contains((Vector2)cabinParent.InverseTransformPoint(p)));
        public Transform Root=>root;
        public bool UsesCabinSteering=>true;
        public bool SteeringRegistered=>!CabinMasked||arm.enabled&&GripError<.005f;
        public float GripError=>arm.enabled?Vector3.Distance(arm.transform.TransformPoint(armGrip),cabinParent.TransformPoint(grip+new Vector3(0,0,.025f))):0;
        public float HeadAngle=>Mathf.DeltaAngle(0,actor.transform.localEulerAngles.z);
        public float GripAngle=>0;
        public bool IsBlinking=>art.Blinking(actor.sprite,character,look,1);
        public bool IsLaughing=>art.Laughing(actor.sprite,character,look);
        public bool IsGlancing=>art.Glancing(actor.sprite,character,look);
        public int VisibleAccessories=>0; // No accessory renderers: all are baked into the look.
        public bool OutfitMatches(int c,int i)=>character==c&&look==i&&art.Matches(actor.sprite,c,i,1);
        public static FleetDriverMotion Create(Transform parent,FleetLookArt art)=>art==null?null:new FleetDriverMotion(parent,art);
        FleetDriverMotion(Transform parent,FleetLookArt art)
        {
            this.art=art;cabinParent=parent;var g=new GameObject("Pengemudi / rig");root=g.transform;root.SetParent(parent,false);
            var maskObject=new GameObject("Driver cabin aperture");maskObject.transform.SetParent(parent,false);
            maskSprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            cabinMask=maskObject.AddComponent<SpriteMask>();cabinMask.sprite=maskSprite;cabinMask.alphaCutoff=.5f;cabinMask.isCustomRangeActive=true;cabinMask.backSortingOrder=-2;cabinMask.frontSortingOrder=0;cabinMask.enabled=false;
            // A complete look is one renderer: no native sorting-group registration to recycle on stage changes.
            var body=new GameObject("Complete driving look");body.transform.SetParent(root,false);
            actor=body.AddComponent<SpriteRenderer>();actor.sortingOrder=6;actor.sprite=art.Driving(0,0);
            // Real CGI forelimbs from the existing character masters, not a drawn overlay.
            kittenArm=Resources.Load<Sprite>("AhzaWorldV2/CharacterV6/driver-paw");
            var foxParts=Resources.Load<Sprite>("AhzaWorldV2/FoxV7/fox-parts");
            if(foxParts)foxArm=Sprite.Create(foxParts.texture,new Rect(480,0,120,110),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            var limb=new GameObject("Registered steering forelimb");limb.transform.SetParent(parent,false);
            arm=limb.AddComponent<SpriteRenderer>();arm.sortingOrder=-1;arm.maskInteraction=SpriteMaskInteraction.VisibleInsideMask;arm.enabled=false;
        }
        public void Fit(Vector3 position,float width,Rect window,bool masked,Vector3 wheel){
            root.localPosition=position;root.localScale=Vector3.one*(width/1.2f);aperture=window;grip=wheel;driverWidth=width;
            cabinMask.transform.localPosition=new Vector3(window.center.x,window.center.y,0);
            if(masked)cabinMask.transform.localScale=new Vector3(window.width/maskSprite.bounds.size.x,window.height/maskSprite.bounds.size.y,1);
            cabinMask.enabled=masked;actor.sortingOrder=masked?-1:6;actor.maskInteraction=masked?SpriteMaskInteraction.VisibleInsideMask:SpriteMaskInteraction.None;Reset();
        }
        public void Dispose(){BrightPlayPaint.Release(maskSprite);BrightPlayPaint.Release(foxArm);}
        public void SetCabinSteering(bool baked){UpdateGrip();}
        public void Reset(){reaction.Reset();lean=lift=0;actor.transform.localRotation=Quaternion.identity;actor.transform.localPosition=Vector3.zero;UpdateGrip();}
        public void SetLook(int c,int i){character=c;look=i;actor.sprite=art.Driving(c,i);UpdateGrip();}
        void UpdateGrip(){
            // The shoulder follows the animated pose; the paw stays on the authored
            // steering-wheel rim in body-local coordinates through suspension and pitch.
            var sprite=character==0?kittenArm:foxArm;
            arm.enabled=CabinMasked&&sprite;
            if(!arm.enabled){GripReachRatio=0;return;}
            arm.sprite=sprite;
            // Registered pixel landmarks of the actual arm assets (top-left source coordinates).
            armShoulder=character==0?new Vector2((90-120)/200f,(110-169)/200f):new Vector2((58-60)/100f,(55-91)/100f);
            armGrip=character==0?new Vector2((195-120)/200f,(110-153)/200f):new Vector2((90-60)/100f,(55-76)/100f);
            Vector3 shoulder=cabinParent.InverseTransformPoint(actor.transform.TransformPoint(new Vector3(.15f,-.32f,0)));
            Vector2 target=(Vector2)(grip-shoulder),source=armGrip-armShoulder;
            // Preserve the authored elbow curvature and paw proportions. Independent
            // horizontal scaling produced a rubber-like forelimb in actual render review.
            GripReachRatio=target.magnitude/Mathf.Max(.001f,driverWidth);
            const float aspect=.94f;
            float sx=target.magnitude/Mathf.Max(.001f,new Vector2(source.x,source.y*aspect).magnitude);
            float sy=sx*aspect;
            Vector2 scaled=new Vector2(source.x*sx,source.y*sy);
            Quaternion rotation=Quaternion.Euler(0,0,(Mathf.Atan2(target.y,target.x)-Mathf.Atan2(scaled.y,scaled.x))*Mathf.Rad2Deg);
            arm.transform.localRotation=rotation;arm.transform.localScale=new Vector3(sx,sy,1);
            arm.transform.localPosition=shoulder+new Vector3(0,0,.025f)-rotation*new Vector3(armShoulder.x*sx,armShoulder.y*sy,0);
        }
        public void Pose(float clock,float dt,float effort,float gas,float honk,float brake,bool airborne,bool closed)
        {
            float action=reaction.Advance(dt),smooth=1-Mathf.Exp(-dt*13f);
            float delight=Mathf.Repeat(clock+.7f,7.3f);bool idleSmile=delight>4.8f&&delight<5.8f;
            float lookAside=Mathf.Sin(Mathf.PI*Mathf.Clamp01((Mathf.Repeat(clock,9.1f)-5.8f)/1.3f));
            var pose=art.Pose(character,look,1,closed,action>.25f||honk>.4f||airborne||idleSmile,lookAside>.35f&&effort<.65f);if(actor.sprite!=pose)actor.sprite=pose;
            lean=Mathf.Lerp(lean,-1.4f*gas+2.2f*brake+(airborne?-2f:0),smooth);
            lift=Mathf.Lerp(lift,airborne?.019f:0,smooth);
            // Restrained body follow-through complements the authored face direction.
            float angle=Mathf.Sin(clock*Mathf.PI)*1.3f+Mathf.Sin(clock*Mathf.PI*4)*.45f*effort-2f*honk+lean-2.5f*action+3.1f*lookAside;
            actor.transform.localRotation=Quaternion.Euler(0,0,angle);
            actor.transform.localPosition=new Vector3(-.008f*gas+.009f*brake-.025f*lookAside,Mathf.Sin(clock*3.1f)*.009f+lift+.025f*action+(idleSmile?.006f*Mathf.Sin(clock*18f):0),0);
            UpdateGrip();
        }
    }
}
