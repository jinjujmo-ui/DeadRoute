using UnityEngine;
using UnityEngine.Audio;

namespace DeadRoute
{
    public enum Cue
    {
        Click, Open, Close, Select, Confirm, Denied, Day, Start, End, Supply, Upgrade, Heal, Fortify,
        Pickup, CorePickup, LowHealth, Warning, Wave, Clear, BossWarning, Signal, Victory, Failure,
        Walk, Run, Jump, Land, Shot, Mechanism, Reload, Loaded, Empty, Wall, Hurt, Death,
        Idle, Alert, Chase, Attack, Hit, Kill, Roar, Charge, Rush, Drop, CoreDrop,
        Door, Knock, Latch, Tool, TVOn, Static, Broadcast, TVOff, Blast, Room, Exterior, EnterDoor, Earthquake
    }
    public enum Music { MainMenu, HouseInterior, Combat, BossBattle, Victory, GameOver, Silence }
    public enum Bus { Master, BGM, SFX, UI, Ambient }

    [System.Serializable]
    public class Sound
    {
        public Cue cue;
        public AudioClip[] clips;
        public Bus bus = Bus.SFX;
        [Range(0,1)] public float volume = .35f;
        [Range(.3f,2)] public float pitch = 1;
        [Min(0)] public float cooldown = .05f;
        [Range(1,6)] public int voices = 2;
    }

    [CreateAssetMenu(menuName="Dead Route/Audio Bank")]
    public class AudioBank : ScriptableObject
    {
        public AudioMixer mixer;
        public AudioClip earthquakeFull, earthquakeLoop;
        public Sound[] sounds;
        public MonsterAudioProfile[] monsters;
        public AudioClip mainMenu, houseInterior, combat, bossBattle, victory, gameOver;
        public AudioClip indoorLoop, outdoorLoop, televisionLoop;
        [Range(.5f,1.5f)] public float fade = .85f;
        public AudioClip Track(Music state)
        {
            switch(state)
            {
                case Music.MainMenu: return mainMenu;
                case Music.HouseInterior: return houseInterior;
                case Music.Combat: return combat;
                case Music.BossBattle: return bossBattle;
                case Music.Victory: return victory;
                case Music.GameOver: return gameOver;
                default: return null;
            }
        }
    }
}
