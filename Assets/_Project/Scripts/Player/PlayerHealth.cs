using UnityEngine;

namespace DeadRoute
{
    public class PlayerHealth : MonoBehaviour
    {
        [Min(1)] public int maximum = 100;
        [Min(0)] public float immunity = .6f;
        public int Current { get; private set; }
        public bool Dead => Current <= 0;
        public event System.Action Hurt;
        float vulnerableAt;

        void Awake() => Current = maximum;

        public void Damage(int amount)
        {
            if (Dead || amount <= 0 || Time.time < vulnerableAt || Time.timeScale == 0) return;
            Current = Mathf.Max(0, Current - amount);
            vulnerableAt = Time.time + immunity;
            Hurt?.Invoke();
        }

        public void Heal(int amount)
        {
            if (!Dead && amount > 0) Current = Mathf.Min(maximum, Current + amount);
        }
    }
}
