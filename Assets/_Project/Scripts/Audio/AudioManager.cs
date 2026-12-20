using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace DeadRoute
{
    // One scene-scoped pool for the campaign and its additive interior.
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Current { get; private set; }
        public AudioBank Bank { get; private set; }
        public Music State { get; private set; } = Music.Silence;
        public float Fade { get; private set; } = 1;
        public event System.Action<Cue, AudioSource> Played;
        const int PoolSize = 20;
        readonly System.Random random = new System.Random();
        readonly Dictionary<Cue, Sound> definitions = new Dictionary<Cue, Sound>();
        readonly Dictionary<Cue, float> cooldowns = new Dictionary<Cue, float>();
        readonly Dictionary<Cue, AudioClip> previous = new Dictionary<Cue, AudioClip>();
        readonly Dictionary<Bus, AudioMixerGroup> groups = new Dictionary<Bus, AudioMixerGroup>();
        readonly AudioSource[] pool = new AudioSource[PoolSize];
        readonly bool[] playerStep = new bool[PoolSize];
        readonly Cue[] playing = new Cue[PoolSize];
        readonly float[] expires = new float[PoolSize];
        readonly AudioSource[] music = new AudioSource[2];
        readonly float[] gains = new float[2];
        AudioSource ambience, tv, preview;
        float nextPreview;
        AudioSource longRumble;
        public AudioSource MorningRumble { get; private set; }

        // Reserved for future long events. The morning story uses a pooled one-shot.
        public void BeginRumble(bool repeat)
        {
            EndRumble();
            var clip = repeat ? Bank.earthquakeLoop : Bank.earthquakeFull;
            if (!clip || !definitions.TryGetValue(Cue.Earthquake, out var settings)) return;
            if (!longRumble) longRumble = Source("Extended rumble",settings.bus,false);
            longRumble.clip = clip;
            longRumble.volume = settings.volume;
            longRumble.loop = repeat;
            longRumble.Play();
        }

        public void EndRumble()
        {
            if (longRumble) longRumble.Stop();
            if (MorningRumble && MorningRumble.clip == morningClip) MorningRumble.Stop();
            MorningRumble = null;
        }
        AudioClip morningClip;
        readonly Dictionary<AudioClip,float> attackUntil = new();
        AudioLowPassFilter tvFilter;
        int channel;
        PlayerController player;
        float bed, ambienceTarget;
        Vector3 television;
        bool indoor;
        float nextRoom;
        public static void Ensure(PlayerController owner)
        {
            if (Current || !owner) return;
            var manager = new GameObject("Route Audio").AddComponent<AudioManager>();
            manager.player = owner;
            manager.Bank = Resources.Load<AudioBank>("RouteAudio");
            if (!manager.Bank) { Destroy(manager.gameObject); return; }
            manager.Initialize();
        }

        void Initialize()
        {
            Current = this;
            foreach (var sound in Bank.sounds) if (sound!=null) definitions[sound.cue] = sound;
            if (Bank.mixer)
                foreach (Bus bus in System.Enum.GetValues(typeof(Bus)))
                    foreach(var group in Bank.mixer.FindMatchingGroups(bus.ToString()))
                        if (group.name==bus.ToString()) groups[bus]=group;
            for (int i=0;i<pool.Length;i++) pool[i]=Source("Voice "+i,Bus.SFX,false);
            for (int i=0;i<2;i++) music[i]=Source("Music "+i,Bus.BGM,true);
            ambience=Source("Environment",Bus.Ambient,true);
            tv=Source("Television",Bus.Ambient,true);
            preview=Source("Preview",Bus.UI,false);
            tvFilter=tv.gameObject.AddComponent<AudioLowPassFilter>();
            tvFilter.cutoffFrequency=3300;
        }

        void Start()
        {
            if (Current!=this) return;
            foreach(Bus bus in System.Enum.GetValues(typeof(Bus))) SetVolume(bus,Volume(bus),false);
        }

        void OnDestroy()
        {
            if (Current==this) Current=null;
        }

        AudioSource Source(string title,Bus bus,bool loop)
        {
            var src=new GameObject(title).AddComponent<AudioSource>();
            src.transform.SetParent(transform,false);
            src.playOnAwake=false;
            src.loop=loop;
            src.volume=0;
            src.dopplerLevel=0;
            src.rolloffMode=AudioRolloffMode.Linear;
            src.outputAudioMixerGroup=Group(bus);
            return src;
        }

        public AudioMixerGroup Group(Bus bus) => groups.TryGetValue(bus,out var group)?group:null;
        static string Key(Bus bus) => "DeadRoute.Audio."+bus;
        public float Volume(Bus bus) => PlayerPrefs.GetFloat(Key(bus),bus==Bus.Master?.85f:1f);

        public void SetVolume(Bus bus,float value,bool save=true)
        {
            value=Mathf.Clamp01(value);
            if(Bank.mixer) Bank.mixer.SetFloat(bus+"Volume",Mathf.Log10(Mathf.Max(.0001f,value))*20);
            if(save) PlayerPrefs.SetFloat(Key(bus),value);
        }

        public void Preview(Bus bus)
        {
            if(Time.unscaledTime<nextPreview || !definitions.TryGetValue(Cue.Select,out var sound))return;
            var clip=Pick(Cue.Select,sound.clips);
            if(!clip)return;
            preview.Stop();
            preview.outputAudioMixerGroup=Group(bus);
            preview.clip=clip;
            preview.volume=.35f;
            preview.Play();
            nextPreview=Time.unscaledTime+.12f;
        }

        public MonsterAudioProfile Profile(MonsterData data)
        {
            foreach(var item in Bank.monsters) if(item && item.monster==data) return item;
            return null;
        }

        public static void Play(Cue cue,Vector3? at=null,MonsterAudioProfile monster=null,AudioClip fallback=null)
        {
            if(Current) Current.Emit(cue,at,monster,fallback);
        }

        AudioClip Pick(Cue cue,AudioClip[] clips)
        {
            if(clips==null || clips.Length==0) return null;

            previous.TryGetValue(cue,out var last);
            AudioClip result=null;
            int candidates=0;
            foreach(var clip in clips)
            {
                if(!clip || clip==last) continue;
                if(cue==Cue.Attack && attackUntil.TryGetValue(clip,out float end) && end>Time.unscaledTime) continue;
                if(random.Next(++candidates)==0) result=clip;
            }
            if(result) return result;
            return System.Array.Find(clips, c=>c && (cue!=Cue.Attack || !attackUntil.TryGetValue(c,out float end) || end<=Time.unscaledTime));
        }

        internal void Footstep(Cue cue, Transform actor)
            => Emit(cue,actor.position,null,null,true);

        void Emit(Cue cue,Vector3? at,MonsterAudioProfile monster,AudioClip fallback,bool followPlayer=false)
        {
            if(!definitions.TryGetValue(cue,out var s)) return;
            float now=Time.unscaledTime;
            if(cooldowns.TryGetValue(cue,out float until) && now<until) return;
            var clip=monster ? Pick(cue,monster.Get(cue)) : null;
            if(!clip) clip=Pick(cue,s.clips);
            if(!clip) clip=fallback;
            if(!clip) return;

            int free=-1,oldest=-1,count=0;
            for(int i=0;i<pool.Length;i++)
            {
                if(expires[i]<=now)
                {
                    if(free<0) free=i;
                    continue;
                }
                if(playing[i]!=cue) continue;
                count++;
                if(oldest<0 || expires[i]<expires[oldest]) oldest=i;
            }
            if(count>=s.voices)
            {
                if(cue==Cue.Idle || cue==Cue.Chase || cue==Cue.Kill || cue==Cue.Attack ||
                    cue==Cue.Door || cue==Cue.EnterDoor || cue==Cue.Earthquake) return;
                free=oldest;
            }
            if(free<0)
            {
                if(at.HasValue && cue!=Cue.Blast && cue!=Cue.CoreDrop) return;
                free=0;
                for(int i=1;i<pool.Length;i++) if(expires[i]<expires[free]) free=i;
            }
            var src=pool[free];
            src.Stop();
            src.outputAudioMixerGroup=Group(s.bus);
            src.transform.position=at??Vector3.zero;
            src.spatialBlend=at.HasValue?1:0;
            // The quarter-view listener is about 16 units above the action.
            src.minDistance=indoor?2.5f:14;
            src.maxDistance=indoor?19:39;
            bool vary=monster || cue==Cue.Shot || cue==Cue.Walk || cue==Cue.Run;
            float jitter=vary?(float)random.NextDouble()-.5f:0;
            src.pitch=s.pitch*(monster?monster.pitch:1)*(1+.11f*jitter);
            src.volume=Mathf.Clamp01(s.volume*(monster?monster.volume:1)*(1+.15f*jitter));
            src.clip=clip;
            playerStep[free]=followPlayer;
            playing[free]=cue;
            expires[free]=now+clip.length/src.pitch;
            if(cue==Cue.Attack) attackUntil[clip]=now+.25f;
            previous[cue]=clip;
            cooldowns[cue]=now+s.cooldown;
            if(cue==Cue.Earthquake) { MorningRumble=src; morningClip=clip; }
            src.Play();
            Played?.Invoke(cue,src);
        }

        public void ChangeMusic(Music next)
        {
            var clip=Bank.Track(next);
            State=next;
            if(clip && music[channel].clip==clip) return;
            channel=1-channel;
            var source=music[channel];
            source.Stop();
            source.clip=clip;
            source.volume=gains[channel]=0;
            if(clip) source.Play();
        }

        public void Environment(bool home,Vector3 location)
        {
            indoor=home;
            television=location;
            tv.Stop();
            ambience.Stop();
            ambience.clip=home?Bank.indoorLoop:Bank.outdoorLoop;
            bed=0;
            ambienceTarget=1;
            if(ambience.clip) ambience.Play();
            nextRoom=Time.time+8;
            ChangeMusic(home?Music.HouseInterior:Music.Silence);
        }

        public void Broadcast(bool on)
        {
            tv.Stop();
            if(on)
            {
                tv.transform.position=television;
                tv.spatialBlend=1;
                tv.minDistance=3;
                tv.maxDistance=18;
                tv.clip=Bank.televisionLoop;
                if(tv.clip) tv.Play();
                Play(Cue.TVOn,television);
                Play(Cue.Static,television);
                Play(Cue.Broadcast);
            }
            else Play(Cue.TVOff,television);
        }

        public void SetFade(float value)
        {
            Fade=Mathf.Clamp01(value);
            if(Fade>0) return;
            EndRumble();
            for(int i=0;i<pool.Length;i++)
            {
                if(playing[i]==Cue.Door || playing[i]==Cue.EnterDoor) continue;
                pool[i].Stop();
                expires[i]=0;
            }
            tv.Stop();
            cooldowns.Clear();
        }

        public void Quiet()
        {
            EndRumble();
            ambienceTarget=0;
            tv.Stop();
            ChangeMusic(Music.Silence);
        }

        internal void TrackSteps(Transform actor, bool walking)
        {
            for(int i=0;i<pool.Length;i++)
            {
                if(!playerStep[i] || expires[i]<=Time.unscaledTime) continue;
                if(walking) pool[i].transform.position=actor.position;
                else { pool[i].Stop(); expires[i]=0; }
            }
        }

        void Update()
        {
            float step=Time.unscaledDeltaTime/Mathf.Max(.1f,Bank.fade);
            for(int i=0;i<2;i++)
            {
                gains[i]=Mathf.MoveTowards(gains[i],i==channel && music[i].clip?1:0,step);
                music[i].volume=gains[i]*.38f*Fade;
                if(i!=channel && gains[i]==0 && music[i].isPlaying) music[i].Stop();
            }
            bed=Mathf.MoveTowards(bed,ambienceTarget,step);
            ambience.volume=.18f*bed*Fade;
            tv.volume=.14f*Fade;
            if(indoor && ambienceTarget>0 && player && !player.InMenu && !player.Paused && Time.time>=nextRoom)
            {
                Play(Cue.Room,television);
                nextRoom=Time.time+10+random.Next(8);
            }
        }
    }
}
