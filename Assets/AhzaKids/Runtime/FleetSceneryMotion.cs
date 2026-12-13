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
        int count;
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
            count=0;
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
        {for(int tile=0;tile<2;tile++)for(int i=0;i<count;i++)renderers[tile,i].color=color;}
        public void Advance(float clock)
        {
            for(int i=0;i<count;i++){
                var q=Quaternion.Euler(0,0,Mathf.Sin(clock*Mathf.PI*.5f+i*.93f)*1.8f);
                pivots[0,i].localRotation=pivots[1,i].localRotation=q;
            }
        }
    }
}
