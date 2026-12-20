using UnityEngine;

namespace DeadRoute
{
    public class RangeTarget : MonoBehaviour, IDamageable
    {
        public int durability = 60;
        int remaining;
        void OnEnable() => remaining = durability;
        public void Damage(int amount)
        {
            remaining -= amount;
            if (remaining > 0) return;
            GetComponent<Collider>().enabled = false;
            GetComponent<Renderer>().enabled = false;
            Invoke(nameof(Restore), 2);
        }

        void Restore()
        {
            remaining = durability;
            GetComponent<Collider>().enabled = true;
            GetComponent<Renderer>().enabled = true;
        }
    }
}
