using UnityEngine;
namespace AhzaKids
{
    internal sealed class FleetStandingWardrobe
    {
        readonly FleetLookArt art;
        readonly SpriteRenderer actor;
        int character,look;
        public Transform Root{get;}
        public static FleetStandingWardrobe Create(Transform parent,FleetLookArt art)=>art==null?null:new FleetStandingWardrobe(parent,art);
        FleetStandingWardrobe(Transform parent,FleetLookArt art){
            this.art=art;var g=new GameObject("Standing character / dress-up");Root=g.transform;Root.SetParent(parent,false);
            Root.localPosition=new Vector3(-3.8f,-.35f,0);Root.localScale=Vector3.one*5.25f;
            // Match the former group's external order without registering a group for a single sprite.
            var child=new GameObject("Complete standing look");child.transform.SetParent(Root,false);actor=child.AddComponent<SpriteRenderer>();actor.sortingOrder=6;actor.sprite=art.Standing(0,0);
        }
        public void SetLook(int c,int i){character=c;look=i;actor.sprite=art.Standing(c,i);}
        public bool OutfitMatches(int c,int i)=>character==c&&look==i&&actor.sprite==art.Standing(c,i);
        public void Pose(float clock,bool closed){
            actor.transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(clock*Mathf.PI)*.65f);
            actor.transform.localPosition=Vector3.up*(Mathf.Sin(clock*2f)*.003f);
        }
    }
}
