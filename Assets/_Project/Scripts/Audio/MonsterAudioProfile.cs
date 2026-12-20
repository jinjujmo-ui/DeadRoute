using UnityEngine;

namespace DeadRoute
{
    [CreateAssetMenu(menuName="Dead Route/Monster Audio Profile")]
    public class MonsterAudioProfile : ScriptableObject
    {
        public MonsterData monster;
        public AudioClip[] idleClips, alertClips, chaseClips, attackClips, hitClips, deathClips;
        [Range(.4f,1.8f)] public float pitch = 1;
        [Range(.1f,1.5f)] public float volume = 1;
        public AudioClip[] Get(Cue cue)
        {
            switch (cue)
            {
                case Cue.Idle: return idleClips;
                case Cue.Alert: return alertClips;
                case Cue.Chase: return chaseClips;
                case Cue.Attack: return attackClips;
                case Cue.Hit: return hitClips;
                case Cue.Kill: return deathClips;
                default: return null;
            }
        }
    }
}
