using UnityEngine;
namespace AhzaKids
{
    // The route distance, not a decorative ramp sprite, determines whether an axle has support.
    // Coordinates registered to the original 1536x864 canyon render (road baseline, left/right lip).
    public static class FleetCanyonCourse
    {
        public const float Center=104f,Width=20f,Start=Center-Width*.5f,End=Center+Width*.5f;
        public const float Checkpoint=88f,Lip=Start+Width*.380f,Landing=Start+Width*.655f;
        public const float ArtCenterY=(.413f-.5f)*Width*9f/16f;
        public const float LaunchSlope=.40f,DropThreshold=-1.8f;
        public const int Reward=5;
        public static bool Contains(float x)=>x>=Start&&x<=End;
        public static bool Supported(float x)=>x<=Lip||x>=Landing;
        public static float Surface(float x)
        {
            if(!Contains(x))return 0;
            if(!Supported(x))return -6f; // shadow plane only; never used as a landing surface
            float u=(x-Start)/Width;
            if(u<=.380f)return .82f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.380f,u));
            if(u<.95f)return Mathf.Lerp(.39f,-.48f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.655f,.95f,u)));
            return Mathf.Lerp(-.48f,0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.95f,1,u)));
        }
    }
}
