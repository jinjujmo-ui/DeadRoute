using UnityEngine;

namespace DeadRoute
{
    public class BossRush : MonoBehaviour
    {
        AlienAI boss;
        DayManager game;
        float normal, next;
        bool charging;
        public void Setup(AlienAI source, DayManager owner)
        {
            boss = source;
            game = owner;
            normal = boss.agent.speed;
            next = Time.time + 4;
        }

        void Update()
        {
            if (!game || !game.Fighting || !boss.agent.enabled || Time.timeScale == 0) return;
            if (Time.time >= next)
            {
                next = Time.time + 6;
                charging = true;
                AudioManager.Play(Cue.Charge,transform.position);
                game.Notify("렌치   /   상위 개체가 달려온다! 옆으로 피해!", 1.5f);
            }
            float left = next - Time.time;
            if (charging && left <= 5)
            {
                charging = false;
                AudioManager.Play(Cue.Rush,transform.position);
            }
            boss.agent.speed = left > 5 ? .3f : left > 3.6f ? normal * 2.4f : normal;
        }
    }
}
