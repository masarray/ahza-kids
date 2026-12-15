using UnityEngine;
namespace AhzaKids
{
    // One registered look ID owns both complete poses. No clothing or accessory
    // sprite is composited onto the actor at runtime.
    internal sealed class FleetLookArt
    {
        public const int Count=12,Winter=3;
        readonly Sprite[,,] poses=new Sprite[2,Count,2];
        readonly Sprite[,] kittenDefaultExpressions=new Sprite[2,3];
        readonly Sprite[,,] drivingExpressions=new Sprite[2,Count,4];
        public bool HasDrivingExpressions=>drivingExpressions[0,0,0]&&drivingExpressions[1,2,3]&&drivingExpressions[0,Winter,3]&&drivingExpressions[1,Winter,3];
        public bool HasExpressions=>kittenDefaultExpressions[0,0]&&kittenDefaultExpressions[1,0];
        public static FleetLookArt Load()
        {
            var atlas=new[]{Resources.Load<Sprite>("AhzaWorldV2/LookV9/kitten"),Resources.Load<Sprite>("AhzaWorldV2/LookV9/musang")};
            foreach(var a in atlas)if(!a||a.texture.width!=768||a.texture.height!=1152)return null;
            var art=new FleetLookArt();
            for(int c=0;c<2;c++)for(int i=0;i<Winter;i++)for(int p=0;p<2;p++){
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
                for(int c=0;c<2;c++)for(int i=0;i<Winter;i++)for(int e=0;e<4;e++){
                    var sprite=Sprite.Create(faces[c].texture,new Rect(e*320,(2-i)*320,320,320),new Vector2(.5f,.5f),320f/1.2f,0,SpriteMeshType.FullRect);
                    sprite.name="look-"+c+"-"+i+"-driving"+suffix[e];art.drivingExpressions[c,i,e]=sprite;
                }
            }
            string[] names={"kitten","musang"},winterSuffix={"","-blink","-laugh","-glance"};
            for(int c=0;c<2;c++){
                var standing=Resources.Load<Sprite>("AhzaWorldV2/TerrainV13/winter-"+names[c]+"-standing");
                var driving=Resources.Load<Sprite>("AhzaWorldV2/TerrainV13/winter-"+names[c]+"-driver");
                if(!standing||!driving||standing.texture.width!=384||standing.texture.height!=384||driving.texture.width!=1280||driving.texture.height!=320){art.Dispose();return null;}
                var pose=Sprite.Create(standing.texture,new Rect(0,0,384,384),new Vector2(.5f,.5f),320,0,SpriteMeshType.FullRect);
                pose.name="look-"+c+"-3-standing";art.poses[c,Winter,0]=pose;
                for(int e=0;e<4;e++){
                    var frame=Sprite.Create(driving.texture,new Rect(e*320,0,320,320),new Vector2(.5f,.5f),320f/1.2f,0,SpriteMeshType.FullRect);
                    frame.name="look-"+c+"-3-driving"+winterSuffix[e];art.drivingExpressions[c,Winter,e]=frame;
                }
            }
            // V14: each new colorway owns a baked registered standing cell and four
            // driving expressions. No runtime recolor, extra body renderer or altered mask.
            for(int c=0;c<2;c++){
                var collection=Resources.Load<Sprite>("AhzaWorldV2/LookV14/"+names[c]+"-collection");
                if(!collection||collection.texture.width!=1280||collection.texture.height!=1024){art.Dispose();return null;}
                for(int i=0;i<2;i++){
                    int id=i+4;
                    var pose=Sprite.Create(collection.texture,new Rect(i*384,640,384,384),new Vector2(.5f,.5f),320,0,SpriteMeshType.FullRect);
                    pose.name="look-"+c+"-"+id+"-standing";art.poses[c,id,0]=pose;
                    for(int e=0;e<4;e++){
                        var frame=Sprite.Create(collection.texture,new Rect(e*320,(1-i)*320,320,320),new Vector2(.5f,.5f),320f/1.2f,0,SpriteMeshType.FullRect);
                        frame.name="look-"+c+"-"+id+"-driving"+winterSuffix[e];art.drivingExpressions[c,id,e]=frame;
                    }
                }
            }
            // Three additional two-look atlases preserve the registered CGI poses and stable IDs.
            for(int c=0;c<2;c++)for(int pack=0;pack<3;pack++){
                var collection=Resources.Load<Sprite>("AhzaWorldV2/LookV14/"+names[c]+"-fashion-"+(pack+1));
                if(!collection||collection.texture.width!=1280||collection.texture.height!=1024){art.Dispose();return null;}
                for(int i=0;i<2;i++){
                    int id=6+pack*2+i;
                    var pose=Sprite.Create(collection.texture,new Rect(i*384,640,384,384),new Vector2(.5f,.5f),320,0,SpriteMeshType.FullRect);
                    pose.name="look-"+c+"-"+id+"-standing";art.poses[c,id,0]=pose;
                    for(int e=0;e<4;e++){
                        var frame=Sprite.Create(collection.texture,new Rect(e*320,(1-i)*320,320,320),new Vector2(.5f,.5f),320f/1.2f,0,SpriteMeshType.FullRect);
                        frame.name="look-"+c+"-"+id+"-driving"+winterSuffix[e];art.drivingExpressions[c,id,e]=frame;
                    }
                }
            }
            if(!art.HasDrivingExpressions){art.Dispose();return null;}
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
        readonly SpriteRenderer actor;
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
        public int RendererCount=>root.GetComponentsInChildren<SpriteRenderer>(true).Length;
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
        }
        public void Fit(Vector3 position,float width,Rect window,bool masked){
            root.localPosition=position;root.localScale=Vector3.one*(width/1.2f);aperture=window;
            cabinMask.transform.localPosition=new Vector3(window.center.x,window.center.y,0);
            if(masked)cabinMask.transform.localScale=new Vector3(window.width/maskSprite.bounds.size.x,window.height/maskSprite.bounds.size.y,1);
            cabinMask.enabled=masked;actor.sortingOrder=masked?-1:6;actor.maskInteraction=masked?SpriteMaskInteraction.VisibleInsideMask:SpriteMaskInteraction.None;Reset();
        }
        public void Dispose(){BrightPlayPaint.Release(maskSprite);}
        public void Reset(){reaction.Reset();lean=lift=0;actor.transform.localRotation=Quaternion.identity;actor.transform.localPosition=Vector3.zero;}
        public void SetLook(int c,int i){character=c;look=i;actor.sprite=art.Driving(c,i);}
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

        }
    }
}
