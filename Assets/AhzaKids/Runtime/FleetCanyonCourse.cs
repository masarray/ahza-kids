using UnityEngine;
namespace AhzaKids
{
    // The route distance, not a decorative ramp sprite, determines whether an axle has support.
    // The continuous terrain shader receives these same registered route coordinates.
    public static class FleetCanyonCourse
    {
        public const float Center=104f,Width=20f,Start=Center-Width*.5f,End=Center+Width*.5f;
        public const float Checkpoint=88f,Lip=Start+Width*.380f,Landing=Start+Width*.655f;
        public const float RampStart=Start+Width*.22f,RampRise=.82f;
        public const float LaunchSlope=.40f,DropThreshold=-1.8f;
        public const int Reward=5;
        public static bool Contains(float x)=>x>=Start&&x<=End;
        public static bool Supported(float x)=>x<=Lip||x>=Landing;
        // Both road banks have the ordinary mountain datum. Surface adds
        // only the independent launch device for wheel contact.
        public const float RoadDatum=0f;
        public const float MaxFramingLift=1.25f;
        public static float FrameLift(int region,float x)=>region==3?MaxFramingLift*Mathf.SmoothStep(0,1,Mathf.InverseLerp(64,Checkpoint,x))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(End+2,End+22,x))):0;
        public static float Surface(float x)
        {
            if(!Contains(x))return RoadDatum;
            if(!Supported(x))return -6f; // shadow plane only; never used as a landing surface
            if(x<=Lip){float t=Mathf.InverseLerp(RampStart,Lip,x);return RampRise*(.22f*t+.78f*t*t);}
            // The opposite cliff has a straight, level exit, continuous with the road.
            return RoadDatum;
        }
    }
}
