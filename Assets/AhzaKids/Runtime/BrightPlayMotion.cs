using UnityEngine;

namespace AhzaKids
{
    // Single owner of the animated rig transforms. Registered sprites and sorting stay untouched.
    [DisallowMultipleComponent]
    public sealed class BrightPlayMotion : MonoBehaviour
    {
        struct Rest
        {
            public Transform node;
            public Vector3 position, scale;
            public Quaternion rotation;
            public Rest(Transform t) { node=t; position=t.localPosition; scale=t.localScale; rotation=t.localRotation; }
            public void Restore() { if(!node)return; node.localPosition=position; node.localScale=scale; node.localRotation=rotation; }
        }
        Rest vehicle, torso, head, eyeL, eyeR, arm, steering, rear, front;
        Transform handGrip, steeringGrip;
        bool initialized;
        double elapsed;
        float reaction, hold, wheelSpeed, targetWheelSpeed, wheelAngle, steeringValue, targetSteering;
        public bool IsInitialized => initialized;
        public float WheelAngle => wheelAngle;
        public float ReactionAmount => reaction;
        public float BlinkAmount { get; private set; }
        const string CabinPath = "VehicleRoot/Cabin";
        const string TorsoPath = CabinPath + "/Torso";

        public bool Initialize()
        {
            if(initialized) return true;
            var v=transform.Find("VehicleRoot");
            var t=transform.Find(TorsoPath);
            var h=transform.Find(TorsoPath+"/Head");
            var l=transform.Find(TorsoPath+"/Head/EyeLeft");
            var r=transform.Find(TorsoPath+"/Head/EyeRight");
            var a=transform.Find(TorsoPath+"/Arm");
            var s=transform.Find(CabinPath+"/Steering");
            var rw=transform.Find("VehicleRoot/RearWheel");
            var fw=transform.Find("VehicleRoot/FrontWheel");
            var hg=a?a.Find("Socket_hand-grip"):null;
            var sg=s?s.Find("Socket_steering-grip"):null;
            if(!v||!t||!h||!l||!r||!a||!s||!rw||!fw||!hg||!sg) return false;
            vehicle=new Rest(v);torso=new Rest(t);head=new Rest(h);eyeL=new Rest(l);eyeR=new Rest(r);
            arm=new Rest(a);steering=new Rest(s);rear=new Rest(rw);front=new Rest(fw);
            handGrip=hg;steeringGrip=sg;initialized=true;
            ResetMotion();
            return true;
        }
        void OnEnable() { if(!Initialize()) Debug.LogError("Bright Play motion: registered rig missing",this); }
        void Update() { Advance(Time.deltaTime); }
        void OnDisable() { ResetMotion(); initialized=false; }
        static float Finite(float x) => float.IsNaN(x)||float.IsInfinity(x)?0:x;
        public void SetWheelSpeed(float degreesPerSecond) => targetWheelSpeed=Mathf.Clamp(Finite(degreesPerSecond),-720,720);
        public void SetSteering(float normalized) => targetSteering=Mathf.Clamp(Finite(normalized),-1,1);
        public void React() { if(initialized) hold=.48f; }
        public void ResetMotion()
        {
            elapsed=0;reaction=hold=wheelSpeed=targetWheelSpeed=wheelAngle=steeringValue=targetSteering=BlinkAmount=0;
            if(!initialized)return;
            vehicle.Restore();torso.Restore();head.Restore();eyeL.Restore();eyeR.Restore();
            arm.Restore();steering.Restore();rear.Restore();front.Restore();
        }
        static float Approach(float current,float target,float rate,float dt)
            => target+(current-target)*Mathf.Exp(-rate*dt);
        static float Smooth(float x) { x=Mathf.Clamp01(x);return x*x*(3-2*x); }
        public void Advance(float deltaSeconds)
        {
            if(!initialized||float.IsNaN(deltaSeconds)||float.IsInfinity(deltaSeconds)||deltaSeconds<=0)return;
            // Bounded catch-up: avoid large visible jumps after suspend/resume.
            float dt=Mathf.Min(deltaSeconds,.1f);
            elapsed+=dt;
            hold=Mathf.Max(0,hold-dt);
            reaction=Approach(reaction,hold>0?1:0,hold>0?13:7,dt);
            steeringValue=Approach(steeringValue,targetSteering,10,dt);
            float nextSpeed=Approach(wheelSpeed,targetWheelSpeed,9,dt);
            // Exact integral for the exponentially smoothed speed.
            wheelAngle=Mathf.Repeat(wheelAngle+targetWheelSpeed*dt+(wheelSpeed-targetWheelSpeed)*(1-Mathf.Exp(-9*dt))/9,360);
            wheelSpeed=nextSpeed;
            ApplyPose();
        }
        void ApplyPose()
        {
            float idle=Mathf.Sin((float)(elapsed%2.8)/2.8f*2*Mathf.PI);
            // A short smooth blink, separated from the slower breathing/idle motion.
            float phase=(float)(elapsed%3.7);
            BlinkAmount=Smooth(1-Mathf.Abs(phase-2.8f)/.105f);
            float eyeHeight=1-.88f*BlinkAmount;
            vehicle.node.localPosition=vehicle.position+Vector3.up*(.025f*idle+.09f*reaction);
            torso.node.localScale=Vector3.Scale(torso.scale,new Vector3(1-.025f*reaction,1+.035f*reaction,1));
            head.node.localRotation=head.rotation*Quaternion.Euler(0,0,2.2f*idle+5*reaction-2*steeringValue);
            head.node.localScale=Vector3.Scale(head.scale,new Vector3(1+.035f*reaction,1-.035f*reaction,1));
            eyeL.node.localScale=Vector3.Scale(eyeL.scale,new Vector3(1,eyeHeight,1));
            eyeR.node.localScale=Vector3.Scale(eyeR.scale,new Vector3(1,eyeHeight,1));
            steering.node.localRotation=steering.rotation*Quaternion.Euler(0,0,-18*steeringValue);
            rear.node.localRotation=rear.rotation*Quaternion.Euler(0,0,-wheelAngle);
            front.node.localRotation=front.rotation*Quaternion.Euler(0,0,-wheelAngle);
            // Keep the hand attached to the wheel grip with a bounded rigid-part reach correction.
            arm.node.localRotation=arm.rotation;arm.node.localScale=arm.scale;
            var parent=arm.node.parent;
            Vector3 pivot=arm.node.localPosition;
            Vector3 from=parent.InverseTransformPoint(handGrip.position)-pivot;
            Vector3 to=parent.InverseTransformPoint(steeringGrip.position)-pivot;
            float length=from.magnitude;
            if(length>1e-5f&&to.sqrMagnitude>1e-10f)
            {
                float angle=Mathf.Clamp(Vector2.SignedAngle(from,to),-30,30);
                float reach=Mathf.Clamp(to.magnitude/length,.85f,1.15f);
                arm.node.localRotation=arm.rotation*Quaternion.Euler(0,0,angle);
                arm.node.localScale=arm.scale*reach;
            }
        }
    }
}
