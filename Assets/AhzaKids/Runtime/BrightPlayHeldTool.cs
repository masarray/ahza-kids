using UnityEngine;
namespace AhzaKids
{
    // Single reusable visual for the captured finger. No cloning per gesture/frame.
    internal sealed class BrightPlayHeldTool : System.IDisposable
    {
        readonly SpriteRenderer renderer;
        public bool Visible=>renderer&&renderer.enabled;
        public bool Snapped{get;private set;}
        public Vector3 Center=>renderer?renderer.bounds.center:Vector3.zero;
        public BrightPlayHeldTool(Transform parent,Material material)
        {
            var node=new GameObject("Runtime_HeldTool");node.transform.SetParent(parent,false);
            renderer=node.AddComponent<SpriteRenderer>();renderer.sharedMaterial=material;
            renderer.sortingOrder=490;renderer.enabled=false;
        }
        public void Show(Sprite sprite,Vector3 center,float size,bool snapped)
        {
            if(!renderer||!sprite)return;
            if(renderer.sprite!=sprite)renderer.sprite=sprite;
            float scale=size/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y);
            renderer.transform.localScale=Vector3.one*scale;
            renderer.transform.position=new Vector3(center.x,center.y,0);
            renderer.transform.position+=new Vector3(center.x,center.y,0)-renderer.bounds.center;
            renderer.color=new Color(1,1,1,snapped?1f:.88f);Snapped=snapped;renderer.enabled=true;
        }
        public void Hide(){if(renderer)renderer.enabled=false;Snapped=false;}
        public void Dispose(){if(renderer)BrightPlayPaint.Release(renderer.gameObject);}
    }
}
