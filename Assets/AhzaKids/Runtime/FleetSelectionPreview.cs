using UnityEngine;
namespace AhzaKids
{
    // Standalone selection specimen; not the production journey entry point.
    public sealed class FleetSelectionPreview : MonoBehaviour
    {
        [SerializeField] FleetVehicleView fleet;
        [SerializeField] Camera view;
        [SerializeField] SpriteRenderer previous,next;
        bool hadTouch;
        public void Configure(FleetVehicleView f,Camera c,SpriteRenderer p,SpriteRenderer n){fleet=f;view=c;previous=p;next=n;}
        void Start(){if(!fleet||!fleet.Initialize())Debug.LogError("Fleet V1 registration failed",this);}
        public bool Choose(Vector2 screen)
        {
            if(!fleet||!view||!view.pixelRect.Contains(screen))return false;
            var p=view.ScreenToWorldPoint(new Vector3(screen.x,screen.y,-view.transform.position.z));
            if(previous&&previous.bounds.Contains(new Vector3(p.x,p.y,previous.bounds.center.z)))return fleet.Cycle(-1);
            if(next&&next.bounds.Contains(new Vector3(p.x,p.y,next.bounds.center.z)))return fleet.Cycle(1);
            return false;
        }
        void Update()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if(Input.touchCount>0){hadTouch=true;var t=Input.GetTouch(0);if(t.phase==TouchPhase.Began)Choose(t.position);}
            else if(hadTouch){if(!Input.GetMouseButton(0))hadTouch=false;}
            else if(Input.GetMouseButtonDown(0))Choose(Input.mousePosition);
            if(Input.GetKeyDown(KeyCode.LeftArrow))fleet.Cycle(-1);
            if(Input.GetKeyDown(KeyCode.RightArrow))fleet.Cycle(1);
#endif
        }
    }
}
