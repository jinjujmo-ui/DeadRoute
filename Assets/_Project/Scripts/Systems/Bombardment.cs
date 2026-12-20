using UnityEngine;
using System.Collections;

namespace DeadRoute
{
    public partial class DayManager
    {
        AudioClip rumble;

        void Bombard()
        {
            State=Phase.Bombardment;
            AudioManager.Current?.Quiet();
            AudioManager.Play(Cue.Warning);
            player.ShowMenu(true);
            StartCoroutine(Finale());
        }

        IEnumerator Shake(float duration,float strength)
        {
            // A skipped morning conversation must not move the outdoor camera back into the house.
            var phase = State;
            var view=player.view.transform;
            Vector3 origin=view.position;
            for(float time=0;time<duration;time+=Time.deltaTime)
            {
                if (!player.Indoors || State != phase) yield break;
                view.position=origin+Random.insideUnitSphere*strength*(1-time/duration);
                yield return null;
            }
            if (player.Indoors && State == phase) view.position=origin;
        }

        IEnumerator Finale()
        {
            const int rate=22050;
            float[] samples=new float[rate*3];
            float noise=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/rate;
                noise=Mathf.Lerp(noise,Random.Range(-1f,1f),.065f);
                samples[i]=(noise+.26f*Mathf.Sin(305*t))*Mathf.Exp(-3*(t%.98f))*(1-t/3);
            }
            rumble=AudioClip.Create("Impact",samples.Length,1,rate,false);
            rumble.SetData(samples,0);
            yield return new WaitForSecondsRealtime(.65f);
            AudioManager.Play(Cue.Blast,fallback:rumble);
            var dust=new GameObject("Dust").AddComponent<ParticleSystem>();
            dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            dust.transform.position=player.transform.position+Vector3.up*3;
            var main=dust.main;
            main.loop=false;
            main.startLifetime=2.6f;
            main.startSpeed=1.8f;
            main.startSize=.075f;
            main.gravityModifier=.18f;
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial=glow;
            var shape=dust.shape;
            shape.shapeType=ParticleSystemShapeType.Sphere;
            shape.radius=2;
            dust.Emit(90);
            Destroy(dust.gameObject,4);
            StartCoroutine(Shake(2.8f,.23f));
            for(float t=0;t<3;t+=Time.deltaTime)
            {
                flash.color=Color.Lerp(new Color(1,.85f,.57f,.8f),Color.black,Mathf.Clamp01(t/3+.17f*Mathf.Sin(11*t)));
                yield return null;
            }
            durability=Mathf.Max(0,durability-bombDamage);
            bool won=durability>=threshold && (!requireCore || Installed);
            flash.color=Color.clear;
            yield return new WaitForSecondsRealtime(.35f);
            AudioManager.Current?.ChangeMusic(won ? Music.Victory : Music.GameOver);
            AudioManager.Play(won ? Cue.Victory : Cue.Failure);
            veil.color=won ? new Color(.03f,.06f,.09f,.22f) : Color.black;
            Talk(won ? "win" : "loss",()=>Result(won));
        }
    }
}
