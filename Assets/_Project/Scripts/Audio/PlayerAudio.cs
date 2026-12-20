using UnityEngine;

namespace DeadRoute
{
    public sealed class PlayerAudio : MonoBehaviour
    {
        PlayerController player;
        PlayerHealth health;
        CharacterController motor;
        float prior, offGround, warning, travel;
        int animationId;
        bool airborne;
        void Awake()
        {
            player=GetComponent<PlayerController>();
            motor=GetComponent<CharacterController>();
            health=GetComponent<PlayerHealth>();
            health.Hurt+=OnHurt;
        }
        void OnDestroy(){ if(health) health.Hurt-=OnHurt; }

        void OnHurt()
        {
            AudioManager.Play(health.Dead?Cue.Death:Cue.Hurt,transform.position);
            if(health.Dead) AudioManager.Current?.Quiet();
        }

        void StopSteps()
        {
            animationId=0;
            travel=0;
            AudioManager.Current?.TrackSteps(transform,false);
        }

        void LateUpdate()
        {
            if(!player || player.InMenu || player.Paused || health.Dead || !motor.enabled)
            {
                airborne=false;
                StopSteps();
                return;
            }
            if(health.Current*4<=health.maximum && Time.time>=warning)
            {
                AudioManager.Play(Cue.LowHealth);
                warning=Time.time+6;
            }
            if(!motor.isGrounded)
            {
                if(!airborne){offGround=Time.time;airborne=true;}
                StopSteps();
                return;
            }
            if(airborne && Time.time-offGround>.18f) AudioManager.Play(Cue.Land,transform.position);
            airborne=false;
            var state=player.model.IsInTransition(0) ? player.model.GetNextAnimatorStateInfo(0) :
                player.model.GetCurrentAnimatorStateInfo(0);
            bool run=state.IsName("Run");
            float speed=Vector3.ProjectOnPlane(motor.velocity,Vector3.up).magnitude;
            if((!run && !state.IsName("Walk")) || speed<.2f)
            {
                StopSteps();
                return;
            }

            AudioManager.Current?.TrackSteps(transform,true);
            // Foot contacts in the current Generic rig. Distance gates slow/sliding movement.
            float phase=state.normalizedTime-(run?.25f:.1f);
            float stride=(run ? player.run*.4375f : player.walk*.625f);
            if(animationId!=state.shortNameHash)
            {
                prior=phase;
                travel=stride*.65f;
            }
            travel+=speed*Time.deltaTime;
            if(Mathf.FloorToInt(phase*2)>Mathf.FloorToInt(prior*2) && travel>=stride*.85f)
            {
                AudioManager.Current?.Footstep(SurfaceStep(run),transform);
                travel=0;
            }
            animationId=state.shortNameHash;
            prior=phase;
        }

        static Cue SurfaceStep(bool running)
        {
            // Concrete is the only surface bank currently installed.
            return running ? Cue.Run : Cue.Walk;
        }
    }
}
