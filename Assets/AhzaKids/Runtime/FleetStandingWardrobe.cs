using UnityEngine;
namespace AhzaKids
{
    internal sealed class FleetStandingWardrobe
    {
        readonly FleetLookArt art;
        readonly SpriteRenderer actor;
        int character,look;
        FleetPoseResponse reaction;
        public bool Reacting=>reaction.Active;
        public bool IsBlinking=>art.Blinking(actor.sprite,character,look,0);
        public bool React()=>reaction.Trigger();
        public bool Hit(Vector3 p)=>Root.gameObject.activeInHierarchy&&actor.enabled&&actor.bounds.Contains(p);
        public void Reset(){reaction.Reset();actor.transform.localPosition=Vector3.zero;actor.transform.localRotation=Quaternion.identity;actor.transform.localScale=Vector3.one;}
        public Transform Root{get;}
        public static FleetStandingWardrobe Create(Transform parent,FleetLookArt art)=>art==null?null:new FleetStandingWardrobe(parent,art);
        FleetStandingWardrobe(Transform parent,FleetLookArt art){
            this.art=art;var g=new GameObject("Standing character / dress-up");Root=g.transform;Root.SetParent(parent,false);
            Root.localPosition=new Vector3(-3.8f,-.35f,0);Root.localScale=Vector3.one*5.25f;
            // Match the former group's external order without registering a group for a single sprite.
            var child=new GameObject("Complete standing look");child.transform.SetParent(Root,false);actor=child.AddComponent<SpriteRenderer>();actor.sortingOrder=6;actor.sprite=art.Standing(0,0);
        }
        public void SetLook(int c,int i){character=c;look=i;actor.sprite=art.Standing(c,i);}
        public bool OutfitMatches(int c,int i)=>character==c&&look==i&&art.Matches(actor.sprite,c,i,0);
        public void Pose(float clock,float dt,bool closed){
            float action=reaction.Advance(dt);
            float delight=Mathf.Repeat(clock+.7f,7.3f);var pose=art.Pose(character,look,0,closed,action>.25f||(delight>4.8f&&delight<5.8f));if(actor.sprite!=pose)actor.sprite=pose;
            float stretch=1+.018f*Mathf.Sin(clock*2f)+.035f*action;
            actor.transform.localScale=new Vector3(1-(stretch-1)*.55f,stretch,1);
            actor.transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(clock*Mathf.PI)*.65f+2.2f*action);
            // Compensate around the lower cell edge so the feet stay close to the floor.
            actor.transform.localPosition=Vector3.up*(.60f*(stretch-1)+.028f*Mathf.Max(0,action));
        }
    }
}
