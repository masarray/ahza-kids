using System;
using UnityEngine;

namespace AhzaKids
{
    // Two copies of at most four moving trees. Rebind only on destination changes.
    // The authored PNGs have centered pivots; a parent pivot anchors the tree at its trunk.
    internal sealed class FleetSceneryMotion
    {
        [Serializable] sealed class Catalog { public Tree[] trees; }
        [Serializable] sealed class Tree { public string key;public int world,width,height;public float x,y,pivotX,pivotY; }
        sealed class Item { public Tree data;public Sprite sprite;public bool premium; }
        readonly Item[] items;
        readonly Transform[,] pivots=new Transform[2,4];
        readonly SpriteRenderer[,] renderers=new SpriteRenderer[2,4];
        readonly float[] reactions=new float[4];
        readonly bool[] watered=new bool[4];
        int count;
        public int BindingVersion{get;private set;}
        public int ActiveCount=>count*2;
        public float FirstAngle=>count==0?0:Mathf.DeltaAngle(0,pivots[0,0].localEulerAngles.z);
        public static FleetSceneryMotion Create(SpriteRenderer a,SpriteRenderer b)
        {
            var json=Resources.Load<TextAsset>("AhzaWorldV2/motion-catalog");if(!json)return null;
            var c=JsonUtility.FromJson<Catalog>(json.text);if(c==null||c.trees==null||c.trees.Length!=7)return null;
            var items=new Item[c.trees.Length];int meadow=0,coast=0;
            var premiumTree=Resources.Load<Sprite>("AhzaWorldV2/premium-motion-tree");
            var premiumPalm=Resources.Load<Sprite>("AhzaWorldV2/premium-motion-palm");
            for(int i=0;i<items.Length;i++){
                var t=c.trees[i];if(t.world==0)meadow++;else if(t.world==2)coast++;else return null;
                var s=Resources.Load<Sprite>("AhzaWorldV2/"+t.key);
                if(!s||s.rect.size!=new Vector2(t.width,t.height)||s.pivot!=new Vector2(t.width*.5f,t.height*.5f)||!Mathf.Approximately(s.pixelsPerUnit,100))return null;
                var candidate=t.world==0?premiumTree:premiumPalm;
                bool premium=candidate&&candidate.rect.size==(t.world==0?new Vector2(520,560):new Vector2(620,1024))&&Mathf.Approximately(candidate.pixelsPerUnit,100);
                items[i]=new Item{data=t,sprite=premium?candidate:s,premium=premium};
            }
            if(meadow!=4||coast!=3)return null;return new FleetSceneryMotion(a,b,items);
        }
        FleetSceneryMotion(SpriteRenderer a,SpriteRenderer b,Item[] source)
        {
            items=source;
            for(int tile=0;tile<2;tile++)for(int i=0;i<4;i++){
                var g=new GameObject("Pangkal pohon "+i);g.transform.SetParent((tile==0?a:b).transform,false);pivots[tile,i]=g.transform;
                var s=new GameObject("Pohon").AddComponent<SpriteRenderer>();s.transform.SetParent(g.transform,false);s.sortingOrder=a.sortingOrder+1;renderers[tile,i]=s;g.SetActive(false);
            }
        }
        public void Select(int world)
        {
            count=0;BindingVersion++;Array.Clear(reactions,0,reactions.Length);Array.Clear(watered,0,watered.Length);
            foreach(var item in items){var t=item.data;if(t.world!=world)continue;
                for(int tile=0;tile<2;tile++){
                    var p=pivots[tile,count];var s=renderers[tile,count];s.sprite=item.sprite;
                    p.localPosition=new Vector3((t.x+t.pivotX-800)*.01f,(450-t.y-t.pivotY)*.01f,0);
                    p.localRotation=Quaternion.identity;
                    s.transform.localScale=item.premium?Vector3.one*(t.height/item.sprite.rect.height):Vector3.one;
                    s.transform.localPosition=item.premium?new Vector3(0,t.height*(t.world==2?.0048f:.0047f),0):new Vector3((t.width*.5f-t.pivotX)*.01f,(t.pivotY-t.height*.5f)*.01f,0);
                    p.gameObject.SetActive(true);
                }count++;
            }
            for(int tile=0;tile<2;tile++)for(int i=count;i<4;i++)pivots[tile,i].gameObject.SetActive(false);
        }
        public void SetTint(Color color)
        {
            for(int i=0;i<count;i++){
                Color c=watered[i]?new Color(color.r*.87f,color.g,color.b*.88f,color.a):color;
                for(int tile=0;tile<2;tile++)renderers[tile,i].color=c;
            }
        }
        public bool TryHit(Vector3 point,out int index,out Transform target)
        {
            index=-1;target=null;float best=float.PositiveInfinity;
            for(int tile=0;tile<2;tile++)for(int i=0;i<count;i++){
                var sr=renderers[tile,i];if(!sr.gameObject.activeInHierarchy||!sr.enabled||!sr.bounds.Contains(point))continue;
                float d=(sr.bounds.center-point).sqrMagnitude;if(d>=best)continue;
                best=d;index=i;target=sr.transform;
            }
            return index>=0;
        }
        public bool React(int i){if(i<0||i>=count||reactions[i]>.18f)return false;reactions[i]=.72f;return true;}
        public bool Water(int i){
            if(i<0||i>=count)return false;
            bool first=!watered[i];watered[i]=true;reactions[i]=.72f;return first;
        }
        public void ClearReactions(){Array.Clear(reactions,0,reactions.Length);}
        public void Advance(float clock,float dt)
        {
            for(int i=0;i<count;i++){
                reactions[i]=Mathf.Max(0,reactions[i]-dt);
                float u=1-reactions[i]/.72f;
                float wave=Mathf.Sin(u*Mathf.PI*3)*(1-u)*7f;
                var q=Quaternion.Euler(0,0,Mathf.Sin(clock*Mathf.PI*.5f+i*.93f)*1.8f+wave);
                pivots[0,i].localRotation=pivots[1,i].localRotation=q;
            }
        }
    }

    // A fixed pool for one optional, child-triggered garden action. No rigidbodies,
    // new sprites or coroutines per gesture; the target is the actual scenery renderer.
    internal sealed class FleetTreeWater
    {
        const int Capacity=8;
        const float Duration=.92f,Flight=.48f,Spacing=.055f;
        readonly SpriteRenderer[] drops=new SpriteRenderer[Capacity];
        Transform target;
        float age;
        public int Index{get;private set;}
        public int Binding{get;private set;}
        public bool Active=>target!=null;
        public int Visible{get{int n=0;foreach(var d in drops)if(d.enabled)n++;return n;}}
        public FleetTreeWater(Transform parent,Sprite art)
        {
            var root=new GameObject("Garden water stream");root.transform.SetParent(parent,false);
            for(int i=0;i<Capacity;i++){
                var d=new GameObject("Water drop "+i).AddComponent<SpriteRenderer>();d.transform.SetParent(root.transform,false);
                d.sprite=art;d.sortingOrder=240;d.enabled=false;drops[i]=d;
                d.transform.localScale=Vector3.one*(.24f/Mathf.Max(.01f,art.bounds.size.x));
            }
        }
        public bool Begin(int index,int binding,Transform destination){
            if(Active||!destination)return false;
            Index=index;Binding=binding;target=destination;age=0;return true;
        }
        public void Cancel(){target=null;age=0;foreach(var d in drops)d.enabled=false;}
        public bool Advance(float dt,int binding,Vector3 origin)
        {
            if(!Active)return false;
            if(Binding!=binding||!target.gameObject.activeInHierarchy||Mathf.Abs(target.position.x)>8.7f){Cancel();return false;}
            age+=dt;
            Vector3 end=target.position;
            for(int i=0;i<Capacity;i++){
                float u=(age-i*Spacing)/Flight;var d=drops[i];d.enabled=u>=0&&u<1;
                if(!d.enabled)continue;
                d.transform.position=Vector3.Lerp(origin,end,u)+Vector3.up*(1.55f*4*u*(1-u));
                Vector3 tangent=end-origin+Vector3.up*(6.2f*(1-2*u));
                d.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(tangent.y,tangent.x)*Mathf.Rad2Deg-90);
                d.color=new Color(.70f,.93f,1f,.94f);
            }
            if(age<Duration)return false;
            Cancel();return true;
        }
    }
}
