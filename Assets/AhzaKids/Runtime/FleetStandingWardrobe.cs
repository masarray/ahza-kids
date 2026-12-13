using UnityEngine;
using UnityEngine.Rendering;
namespace AhzaKids
{
    // Standing pose independent of seated rig; both consume the same saved outfit.
    internal sealed class FleetStandingWardrobe
    {
        readonly FleetWardrobeArt art;
        readonly SpriteRenderer[] parts=new SpriteRenderer[FleetWardrobeArt.Slots];
        readonly Transform head;
        Sprite happy,blink;
        readonly SpriteRenderer body;
        int expression;
        bool anatomyDressed;
        int lowerChoice;
        public Transform Root{get;}
        static Transform Joint(Transform parent,string name,Vector3 position){
            var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=position;return g.transform;
        }
        static SpriteRenderer Part(Transform parent,string name,Sprite sprite,int order,Vector3 position,float scale=1){
            var t=Joint(parent,name,position);t.localScale=Vector3.one*scale;var sr=t.gameObject.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=order;sr.enabled=sprite!=null;return sr;
        }
        public static FleetStandingWardrobe Create(Transform parent,FleetWardrobeArt art){
            if(art==null)return null;
            var happy=art.DriverPart("driver-head-happy");var blink=art.DriverPart("driver-head-blink");
            return happy&&blink&&art.StandingBody?new FleetStandingWardrobe(parent,art,happy,blink):null;
        }
        FleetStandingWardrobe(Transform parent,FleetWardrobeArt art,Sprite happy,Sprite blink){
            this.art=art;this.happy=happy;this.blink=blink;
            Root=Joint(parent,"Standing character / dress-up",new Vector3(-3.82f,0,0));Root.localScale=Vector3.one*2;
            Root.gameObject.AddComponent<SortingGroup>().sortingOrder=6;
            body=Part(Root,"Standing body and feet",art.StandingBody,0,Vector3.zero);
            parts[6]=Part(Root,"Celana",null,1,Vector3.zero);
            parts[0]=Part(Root,"Baju",null,2,Vector3.zero);
            parts[7]=Part(Root,"Sepatu",null,3,Vector3.zero);
            // Figma 240x320 cell: 240x220 head canvas at (12,0); neck at (120,146).
            var p=new Vector3(0,.14f,0);var faceOrigin=new Vector3(.12f,.50f,0);
            head=Joint(Root,"Standing head pivot",p);
            parts[4]=Part(head,"Ekspresi",happy,4,faceOrigin-p,2);
            parts[1]=Part(head,"Topi",null,5,faceOrigin-p,2);
            parts[2]=Part(head,"Kacamata",null,6,faceOrigin-p,2);
            parts[3]=Part(head,"Kumis",null,7,faceOrigin-p,2);
            parts[5]=Part(Root,"Aksesori",null,8,faceOrigin,2);
        }
        Sprite Expected(int slot,int choice){
            if(slot==0||slot==6)return art.AnatomicalActive&&!anatomyDressed?null:art.Clothing(slot,choice);
            if(slot==7)return art.Shoes(lowerChoice,choice);
            return slot==4&&choice==0?happy:art.Get(slot,choice);
        }
        public void SetOutfit(int[] outfit){
            if(outfit==null||outfit.Length!=parts.Length)return;
            happy=art.DriverPart("driver-head-happy");blink=art.DriverPart("driver-head-blink");body.sprite=art.StandingBody;
            expression=outfit[4];lowerChoice=outfit[6];
            // Swap complete upper/lower anatomical sections, not a shirt over incompatible fur.
            // Undressed uses the original continuous body; mixed outfits use matching neutral halves.
            anatomyDressed=art.AnatomicalActive&&(outfit[0]>0||outfit[6]>0);
            body.enabled=!anatomyDressed;
            for(int i=0;i<parts.Length;i++){var sr=parts[i];sr.sprite=Expected(i,outfit[i]);sr.enabled=sr.sprite!=null;}
            float neckDrop=art.Character==0?.09f:.07f;
            head.localPosition=new Vector3(0,.14f-neckDrop,0);
            // Face accessories share the neck transform, with character-specific cap and footwear fitting.
            // V8 high-resolution accessories already share the registered face canvas.
            parts[1].transform.localScale=art.DetailActive?Vector3.one*2:new Vector3(art.Character==0?1.90f:2.16f,art.Character==0?1.96f:1.88f,1);
            parts[1].transform.localPosition=new Vector3(.12f,art.DetailActive?.36f:.385f,0);
            parts[5].transform.localPosition=new Vector3(.12f,.50f-neckDrop*.5f,0);
            parts[7].transform.localPosition=art.DetailActive?Vector3.zero:new Vector3(anatomyDressed&&outfit[6]>0?.065f:0,-.018f,0);
            parts[7].transform.localScale=art.DetailActive?Vector3.one:new Vector3(.86f,.94f,1);
        }
        public bool OutfitMatches(int[] outfit){
            if(outfit==null||outfit.Length!=parts.Length||expression!=outfit[4]||lowerChoice!=outfit[6]||body.enabled==anatomyDressed)return false;
            for(int i=0;i<parts.Length;i++){if(i==4)continue;var expected=Expected(i,outfit[i]);if(parts[i].sprite!=expected||parts[i].enabled!=(expected!=null))return false;}
            return true;
        }
        public void Pose(float clock,bool closed){
            head.localRotation=Quaternion.Euler(0,0,Mathf.Sin(clock*Mathf.PI)*1.6f);
            parts[4].sprite=closed?blink:Expected(4,expression);
        }
        static float TargetY(int slot)=>slot==1?1.36f:slot==2||slot==3||slot==4?.77f:slot==5?.08f:slot==0?-.31f:slot==6?-.97f:-1.38f;
        public Vector3 Target(int slot)=>Root.TransformPoint(new Vector3(0,TargetY(slot),0));
        public bool Accepts(int slot,Vector3 world){
            if(slot<0||slot>=parts.Length)return false;
            var p=Root.InverseTransformPoint(world);
            return Mathf.Abs(p.x)<1.12f&&Mathf.Abs(p.y-TargetY(slot))<(slot==7?.35f:slot==6?.43f:.62f);
        }
    }
}
