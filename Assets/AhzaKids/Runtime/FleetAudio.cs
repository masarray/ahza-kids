using System;
using UnityEngine;

namespace AhzaKids
{
    // Two music voices for stage transitions; three bounded foreground voices.
    // Imported resources are owned by Unity, not destroyed by gameplay instances.
    internal sealed class FleetAudio : IDisposable
    {
        const float MusicGain = .78f, DriveMusicGain=.68f, FadeSeconds = .55f;
        public static float StageGain(FleetAdventure.Stage stage)=>stage==FleetAdventure.Stage.Ride?DriveMusicGain:MusicGain;
        static readonly string[] Tracks = { "menu", "garage", "drive", "wash", "wardrobe" };
        static readonly int[] StageTrack = { 0, 1, 2, 3, 0, 4 };
        readonly AudioClip[] music = new AudioClip[Tracks.Length];
        readonly AudioClip[] effects = new AudioClip[5];
        readonly AudioSource[] musicVoices = new AudioSource[2], effectVoices = new AudioSource[3];
        readonly float[] effectCooldown = new float[5];
        readonly GameObject root;
        int desired = -1, active = -1, track = -1;
        bool suspended;
        public enum Effect { Dress, Jump, Landing, Bubble, Wheel }
        public static AudioClip Load(string name) => Resources.Load<AudioClip>("AhzaAudio/" + name);
        public FleetAudio(Transform parent)
        {
            root = new GameObject("Bright Play Audio");
            root.transform.SetParent(parent, false);
            for(int i=0;i<music.Length;i++) music[i]=Load("music_"+Tracks[i]);
            string[] names={"dress","jump","landing","bubble","wheel"};
            for(int i=0;i<effects.Length;i++) effects[i]=Load("sfx_"+names[i]);
            for(int i=0;i<2;i++){musicVoices[i]=Voice(false);musicVoices[i].priority=96;}
            for(int i=0;i<effectVoices.Length;i++) effectVoices[i]=Voice(false);
        }
        AudioSource Voice(bool loop)
        {
            var v=root.AddComponent<AudioSource>();v.playOnAwake=false;
            v.loop=loop;v.spatialBlend=0;v.volume=0;v.dopplerLevel=0;
            v.priority=loop?96:112;return v;
        }
        // Stage selects the opening theme. Continue with all five distinct masters.
        public static int NextTrack(int current,int availableMask)
        {
            for(int n=1;n<=Tracks.Length;n++){
                int candidate=(current+n+Tracks.Length)%Tracks.Length;
                if((availableMask&(1<<candidate))!=0)return candidate;
            }
            return -1;
        }
        public static bool NearEnd(int position,int samples,int frequency)
        {
            return frequency>0&&samples>0&&samples-position<=Mathf.CeilToInt(frequency*FadeSeconds);
        }
        int AvailableMask()
        {
            int mask=0;for(int i=0;i<music.Length;i++)if(music[i])mask|=1<<i;
            return mask;
        }
        public void SetStage(FleetAdventure.Stage stage)
        {
            int next=(int)stage;
            if(next<0||next>=StageTrack.Length)return;
            if(desired!=next){desired=next;track=StageTrack[next];}
            if(suspended||!Application.isPlaying)return;
            StartDesired();
        }
        void StartDesired()
        {
            if(desired<0)return;
            if(track<0||!music[track])track=NextTrack(track,AvailableMask());
            if(track<0)return;
            if(active>=0&&musicVoices[active].clip==music[track]&&musicVoices[active].isPlaying)return;
            int next=active==0?1:0;
            var v=musicVoices[next];
            if(v.clip!=music[track]||!v.isPlaying){v.Stop();v.clip=music[track];v.volume=0;v.Play();}
            active=next;
        }
        public void Play(Effect effect)
        {
            int i=(int)effect;
            if(suspended||!Application.isPlaying||i<0||i>=effects.Length||!effects[i]||effectCooldown[i]>0)return;
            foreach(var voice in effectVoices)
            {
                if(voice.isPlaying)continue;
                voice.clip=effects[i];voice.volume=effect==Effect.Bubble?.25f:.42f;voice.Play();
                effectCooldown[i]=effect==Effect.Bubble?.30f:.12f;return;
            }
        }
        public void Advance(float dt)
        {
            if(suspended||!Application.isPlaying)return;
            for(int i=0;i<effectCooldown.Length;i++)effectCooldown[i]=Mathf.Max(0,effectCooldown[i]-dt);
            if(active>=0){
                var v=musicVoices[active];var clip=v.clip;
                if(clip&&(!v.isPlaying||NearEnd(v.timeSamples,clip.samples,clip.frequency))){
                    int next=NextTrack(track,AvailableMask());
                    if(next>=0&&(next!=track||!v.isPlaying)){track=next;StartDesired();}
                }
            }else StartDesired();
            for(int i=0;i<2;i++)
            {
                var v=musicVoices[i];float goal=i==active?StageGain((FleetAdventure.Stage)desired):0;
                v.volume=Mathf.MoveTowards(v.volume,goal,MusicGain*dt/FadeSeconds);
                if(i!=active&&v.volume==0&&v.clip){v.Stop();v.clip=null;}
            }
        }
        public void Suspend(bool value)
        {
            if(suspended==value)return;suspended=value;
            if(value){
                foreach(var v in musicVoices){v.Stop();v.volume=0;v.clip=null;}
                foreach(var v in effectVoices)v.Stop();
                Array.Clear(effectCooldown,0,effectCooldown.Length);active=-1;
            }else if(Application.isPlaying)StartDesired();
        }
        public void Dispose(){Suspend(true);BrightPlayPaint.Release(root);}
    }
}
