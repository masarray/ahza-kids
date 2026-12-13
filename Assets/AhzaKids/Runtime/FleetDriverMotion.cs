using UnityEngine;
using UnityEngine.Rendering;

namespace AhzaKids
{
    // Full-canvas 120 x 110 source registration. All parts share the same rest origin.
    // Head pivots at the neck; hand and steering use one grip pivot to preserve contact.
    internal sealed class FleetDriverMotion
    {
        readonly Transform root,neck,grip;
        readonly SpriteRenderer face,torso,steering,paw;
        readonly Vector3 steeringContact=Pixel(101,73);
        public bool UsesCabinSteering=>steering&&!steering.enabled;
        public bool SteeringRegistered=>UsesCabinSteering||steering&&steering.flipX&&(steering.transform.localPosition+new Vector3(-steeringContact.x,steeringContact.y,0)*steering.transform.localScale.x).sqrMagnitude<.000001f;
        readonly SpriteRenderer[] accessories=new SpriteRenderer[4];
        Sprite originalTorso;
        readonly FleetWardrobeArt wardrobe;
        int expression;
        bool blinking;
        Sprite happy,blink;
        public Transform Root=>root;
        public float HeadAngle=>Mathf.DeltaAngle(0,neck.localEulerAngles.z);
        public float GripAngle=>Mathf.DeltaAngle(0,grip.localEulerAngles.z);
        public bool IsBlinking=>blinking;
        public int VisibleAccessories { get {int n=0;foreach(var r in accessories)if(r&&r.enabled)n++;return n;} }
        public bool OutfitMatches(int[] choices){if(wardrobe==null)return false;return torso.sprite==(choices[0]==0?originalTorso:wardrobe.Get(0,choices[0]))&&expression==choices[4]&&Matches(0,1,choices)&&Matches(1,2,choices)&&Matches(2,3,choices)&&Matches(3,5,choices);}
        bool Matches(int index,int slot,int[] choices)=>accessories[index].enabled==(choices[slot]>0)&&(!accessories[index].enabled||accessories[index].sprite==wardrobe.Get(slot,choices[slot]));
        static Vector3 Pixel(float x,float y)=>new Vector3((x-60)*.01f,(55-y)*.01f,0);
        static Transform Joint(Transform parent,string name,Vector3 point)
        {
            var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=point;return g.transform;
        }
        static SpriteRenderer Part(Transform parent,string name,Sprite art,int order,Vector3 offset)
        {
            var t=Joint(parent,name,offset);var r=t.gameObject.AddComponent<SpriteRenderer>();r.sprite=art;r.sortingOrder=order;return r;
        }
        public static FleetDriverMotion Create(Transform parent,FleetWardrobeArt wardrobe=null)
        {
            var keys=new[]{"driver-torso","driver-head-happy","driver-head-blink","driver-steering","driver-paw"};
            var parts=new Sprite[keys.Length];
            for(int i=0;i<keys.Length;i++){
                var s=wardrobe!=null?wardrobe.DriverPart(keys[i]):Resources.Load<Sprite>("AhzaWorldV2/"+keys[i]);
                if(!s)return null;
                float scale=s.pixelsPerUnit/100f;
                if((scale!=1&&scale!=2&&scale!=3)||s.rect.size!=new Vector2(120,110)*scale||s.pivot!=new Vector2(60,55)*scale)return null;
                parts[i]=s;
            }
            return new FleetDriverMotion(parent,parts,wardrobe);
        }
        FleetDriverMotion(Transform parent,Sprite[] parts,FleetWardrobeArt wardrobe)
        {
            root=Joint(parent,"Pengemudi / rig",Vector3.zero);
            var group=root.gameObject.AddComponent<SortingGroup>();group.sortingOrder=6;
            this.wardrobe=wardrobe;originalTorso=parts[0];torso=Part(root,"Badan",parts[0],0,Vector3.zero);
            var p=Pixel(54,70);neck=Joint(root,"Leher",p);
            happy=parts[1];blink=parts[2];face=Part(neck,"Kepala",happy,1,-p);
            accessories[0]=Part(neck,"Topi",null,4,-p);accessories[1]=Part(neck,"Kacamata",null,5,-p);accessories[2]=Part(neck,"Kumis",null,6,-p);
            accessories[3]=Part(root,"Aksesori leher",null,2,Vector3.zero);foreach(var r in accessories)r.enabled=false;
            p=Pixel(94,79);grip=Joint(root,"Tangan dan setir",p);
            // Mirror around the actual steering contact, not the centre of the 120x110 canvas.
            steering=Part(grip,"Setir",parts[3],7,new Vector3(steeringContact.x,-steeringContact.y,0)*1.35f);steering.transform.localScale=Vector3.one*1.35f;steering.flipX=true;paw=Part(grip,"Tangan",parts[4],8,-p);
        }
        public void SetCabinSteering(bool baked){steering.enabled=!baked;}
        public void Fit(Vector3 position,float width){root.localPosition=position;root.localScale=Vector3.one*(width/1.2f);Reset();}
        public void Reset(){neck.localRotation=grip.localRotation=Quaternion.identity;ApplyFace(false);}
        void ApplyFace(bool closed){blinking=closed;face.sprite=closed?blink:expression==0||wardrobe==null?happy:wardrobe.Get(4,expression);}
        public void SetOutfit(int[] choices){if(wardrobe==null||choices==null||choices.Length<6)return;originalTorso=wardrobe.DriverPart("driver-torso");happy=wardrobe.DriverPart("driver-head-happy");blink=wardrobe.DriverPart("driver-head-blink");paw.sprite=wardrobe.DriverPart("driver-paw");torso.sprite=choices[0]==0?originalTorso:wardrobe.Get(0,choices[0]);expression=choices[4];neck.localPosition=Pixel(54,70)+Vector3.down*(wardrobe.Character==0?.035f:.025f);SetAccessory(0,1,choices);SetAccessory(1,2,choices);SetAccessory(2,3,choices);SetAccessory(3,5,choices);ApplyFace(false);}
        void SetAccessory(int index,int slot,int[] choices){var r=accessories[index];r.sprite=wardrobe.Get(slot,choices[slot]);r.enabled=r.sprite!=null;}
        public void Pose(float clock,float effort,float honk,float brake,bool closed)
        {
            float idle=Mathf.Sin(clock*Mathf.PI)*1.5f;
            float nod=idle+Mathf.Sin(clock*Mathf.PI*4)*.65f*effort-3.5f*honk+brake*1.4f;
            neck.localRotation=Quaternion.Euler(0,0,nod);
            grip.localRotation=Quaternion.Euler(0,0,Mathf.Sin(clock*Mathf.PI*2)*1.6f*effort+3*honk);
            ApplyFace(closed);
        }
    }
}
