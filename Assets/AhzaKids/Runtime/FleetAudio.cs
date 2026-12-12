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
        static readonly string[] Tracks = { "menu", "garage", "drive", "wash", "menu", "wardrobe" };
        readonly AudioClip[] music = new AudioClip[Tracks.Length];
        readonly AudioClip[] effects = new AudioClip[5];
        readonly AudioSource[] musicVoices = new AudioSource[2], effectVoices = new AudioSource[3];
        readonly float[] effectCooldown = new float[5];
        readonly GameObject root;
        int desired = -1, active = -1;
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
            for(int i=0;i<2;i++) musicVoices[i]=Voice(true);
            for(int i=0;i<effectVoices.Length;i++) effectVoices[i]=Voice(false);
        }
        AudioSource Voice(bool loop)
        {
            var v=root.AddComponent<AudioSource>();v.playOnAwake=false;
            v.loop=loop;v.spatialBlend=0;v.volume=0;v.dopplerLevel=0;
            v.priority=loop?96:112;return v;
        }
        public void SetStage(FleetAdventure.Stage stage)
        {
            desired=(int)stage;
            if(suspended||!Application.isPlaying)return;
            StartDesired();
        }
        void StartDesired()
        {
            if(desired<0||desired>=music.Length||!music[desired])return;
            if(active>=0&&musicVoices[active].clip==music[desired]&&musicVoices[active].isPlaying)return;
            int next=active==0?1:0;
            // If a rapid transition returns to the fading clip, reuse its playback position.
            var v=musicVoices[next];
            if(v.clip!=music[desired]||!v.isPlaying){v.Stop();v.clip=music[desired];v.volume=0;v.Play();}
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
            for(int i=0;i<2;i++)
            {
                var v=musicVoices[i];float goal=i==active?StageGain((FleetAdventure.Stage)desired):0;
                v.volume=Mathf.MoveTowards(v.volume,goal,MusicGain*dt/FadeSeconds);
                if(i!=active&&v.volume==0&&v.isPlaying){v.Stop();v.clip=null;}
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
