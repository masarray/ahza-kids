using UnityEngine;
using UnityEngine.Rendering;

namespace AhzaKids
{
    // Full-canvas 120 x 110 source registration. All parts share the same rest origin.
    // Head pivots at the neck; hand and steering use one grip pivot to preserve contact.
    internal sealed class FleetDriverMotion
    {
        readonly Transform root,neck,grip;
        readonly SpriteRenderer face;
        readonly Sprite happy,blink;
        public Transform Root=>root;
        public float HeadAngle=>Mathf.DeltaAngle(0,neck.localEulerAngles.z);
        public float GripAngle=>Mathf.DeltaAngle(0,grip.localEulerAngles.z);
        public bool IsBlinking=>face.sprite==blink;
        static Vector3 Pixel(float x,float y)=>new Vector3((x-60)*.01f,(55-y)*.01f,0);
        static Transform Joint(Transform parent,string name,Vector3 point)
        {
            var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=point;return g.transform;
        }
        static SpriteRenderer Part(Transform parent,string name,Sprite art,int order,Vector3 offset)
        {
            var t=Joint(parent,name,offset);var r=t.gameObject.AddComponent<SpriteRenderer>();r.sprite=art;r.sortingOrder=order;return r;
        }
        public static FleetDriverMotion Create(Transform parent)
        {
            var keys=new[]{"driver-torso","driver-head-happy","driver-head-blink","driver-steering","driver-paw"};
            var parts=new Sprite[keys.Length];
            for(int i=0;i<keys.Length;i++){
                var s=Resources.Load<Sprite>("AhzaWorldV2/"+keys[i]);
                if(!s||s.rect.size!=new Vector2(120,110)||s.pivot!=new Vector2(60,55)||!Mathf.Approximately(s.pixelsPerUnit,100))return null;
                parts[i]=s;
            }
            return new FleetDriverMotion(parent,parts);
        }
        FleetDriverMotion(Transform parent,Sprite[] parts)
        {
            root=Joint(parent,"Pengemudi / rig",Vector3.zero);
            var group=root.gameObject.AddComponent<SortingGroup>();group.sortingOrder=6;
            Part(root,"Badan",parts[0],0,Vector3.zero);
            var p=Pixel(54,70);neck=Joint(root,"Leher",p);
            happy=parts[1];blink=parts[2];face=Part(neck,"Kepala",happy,1,-p);
            p=Pixel(93,78);grip=Joint(root,"Tangan dan setir",p);
            Part(grip,"Setir",parts[3],2,-p);Part(grip,"Tangan",parts[4],3,-p);
        }
        public void Fit(Vector3 position,float width){root.localPosition=position;root.localScale=Vector3.one*(width/1.2f);Reset();}
        public void Reset(){neck.localRotation=grip.localRotation=Quaternion.identity;face.sprite=happy;}
        public void Pose(float clock,float effort,float honk,float brake,bool closed)
        {
            float idle=Mathf.Sin(clock*Mathf.PI)*1.5f;
            float nod=idle+Mathf.Sin(clock*Mathf.PI*4)*.65f*effort-3.5f*honk+brake*1.4f;
            neck.localRotation=Quaternion.Euler(0,0,nod);
            grip.localRotation=Quaternion.Euler(0,0,Mathf.Sin(clock*Mathf.PI*2)*1.6f*effort+3*honk);
            face.sprite=closed?blink:happy;
        }
    }
}
