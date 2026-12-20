using UnityEngine;

namespace DeadRoute
{
    public sealed class MonsterAudio : MonoBehaviour
    {
        MonsterAudioProfile profile;
        float nextIdle;
        bool alerted, chasing;
        public void Setup(MonsterData data)
        {
            if(AudioManager.Current)profile=AudioManager.Current.Profile(data);
            nextIdle=Time.time+2+Mathf.Abs(GetInstanceID()%43)*.1f;
        }
        public void Sense(float distance,bool detected,bool moving)
        {
            if(detected && !alerted) Emit(Cue.Alert);
            else if(moving && !chasing) Emit(Cue.Chase);
            if(detected && !alerted) moving=false;
            alerted=detected;
            chasing=moving;
            if(!moving && distance<13 && Time.time>=nextIdle)
            {
                Emit(Cue.Idle);
                nextIdle=Time.time+6+Mathf.Abs(GetInstanceID()%5);
            }
        }
        public void Emit(Cue cue) => AudioManager.Play(cue,transform.position,profile);
    }
}
