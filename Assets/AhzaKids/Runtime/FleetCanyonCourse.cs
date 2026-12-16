using UnityEngine;
namespace AhzaKids
{
    // The route distance, not a decorative ramp sprite, determines whether an axle has support.
    // The continuous terrain shader receives these same registered route coordinates.
    public static class FleetCanyonCourse
    {
        public const float Center=116f,Width=24f,Start=Center-Width*.5f,End=Center+Width*.5f;
        public const float Checkpoint=82f,Lip=Start+Width*.380f,Landing=Start+Width*.730f;
        public const float RampStart=Start+Width*.22f,RampRise=1.20f;
        public const float LaunchSlope=.56f,DropThreshold=-2.1f;
        public const int Reward=5;
        // Measured near-deck rail of the admitted V13.3 RGBA master (top-origin).
        // One registration drives both raster placement and circular tire support.
        public const float RampEntryX=46f,RampEntryY=640f,RampLipX=1484f,RampLipY=310f;
        static readonly int[] RailX={46,120,225,350,450,550,650,750,850,950,1050,1150,1250,1350,1430,1484};
        static readonly int[] RailY={640,639,617,607,596,585,570,553,533,509,480,447,409,365,325,310};
        public static float RailHeight(float x)
        {
            float pixel=Mathf.Lerp(RampEntryX,RampLipX,Mathf.InverseLerp(RampStart,Lip,x));
            int i=1;while(i<RailX.Length-1&&pixel>RailX[i])i++;
            float y=Mathf.Lerp(RailY[i-1],RailY[i],Mathf.InverseLerp(RailX[i-1],RailX[i],pixel));
            return RampRise*(RampEntryY-y)/(RampEntryY-RampLipY);
        }
        public static float WheelHeight(float x,float radius)
        {
            if(!Supported(x))return -6f;
            if(x>=Landing||x<RampStart-radius)return RoadDatum;
            float h=RailHeight(x);
            for(int i=0;i<=16;i++){
                float dx=radius*i/16f;
                if(x+dx>Lip)break;
                h=Mathf.Max(h,RailHeight(x+dx)+Mathf.Sqrt(Mathf.Max(0,radius*radius-dx*dx))-radius);
            }
            return h;
        }
        // A circular tire may roll around the upper corner only while its center
        // is above that corner. A wheel below the face cannot acquire support.
        public static bool LandingCorner(float x,float radius,out float height)
        {
            float d=Landing-x;
            if(radius<=0||d<0||d>radius*.85f){height=0;return false;}
            height=Mathf.Sqrt(radius*radius-d*d)-radius;return true;
        }
        public static bool CanCatchLanding(float x,float radius,float tireBottom,float verticalSpeed)
        {
            return LandingCorner(x,radius,out float h)&&verticalSpeed<=0&&tireBottom>=h-.08f&&tireBottom<=h+.08f&&tireBottom>-.65f*radius;
        }
        public static float ProjectedHalfSpan(float span,float axleDelta)
        {
            float delta=Mathf.Clamp(axleDelta,-span*.95f,span*.95f);
            return .5f*Mathf.Sqrt(Mathf.Max(0,span*span-delta*delta));
        }
        // Keep ordinary obstacles completely outside the approach and landing runout.
        public const float ObstacleClearStart=Checkpoint-7f,ObstacleClearEnd=End+14f;
        public static bool ObstacleAllowed(float center,float halfWidth)=>center+halfWidth<ObstacleClearStart||center-halfWidth>ObstacleClearEnd;
        // Continuous horizontal tire-vs-face contact. Only a tire above the deck
        // may cross the bank; a below-deck tire is stopped, never raised.
        public static float ClampCliffStep(float x,float tireBottom,float radius,float step)
        {
            if(step>0&&x>Lip&&x<Landing&&tireBottom<RoadDatum){
                float remaining=Mathf.Max(0,Landing-radius-x);
                return Mathf.Min(step,remaining);
            }
            if(step<0&&x> Lip&&x<Landing&&tireBottom<RampRise){
                float remaining=Mathf.Max(0,x-Lip-radius);
                return Mathf.Max(step,-remaining);
            }
            return step;
        }
        public static bool Contains(float x)=>x>=Start&&x<=End;
        public static bool Supported(float x)=>x<=Lip||x>=Landing;
        // Both road banks have the ordinary mountain datum. Surface adds
        // only the independent launch device for wheel contact.
        public const float RoadDatum=0f;
        public const float MaxFramingLift=1.25f;
        public static float PanoramaBlend(float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(Checkpoint-4,RampStart-8,x))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(End+1,End+22,x)));
        public static float FrameLift(int region,float x)=>region==3?MaxFramingLift*Mathf.SmoothStep(0,1,Mathf.InverseLerp(64,Checkpoint,x))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(End+2,End+22,x))):0;
        public static float Surface(float x)
        {
            if(!Contains(x))return RoadDatum;
            if(!Supported(x))return -6f; // shadow plane only; never used as a landing surface
            if(x<=Lip)return RailHeight(x);
            // The opposite cliff has a straight, level exit, continuous with the road.
            return RoadDatum;
        }
    }
}
