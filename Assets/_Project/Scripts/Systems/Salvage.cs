using UnityEngine;

namespace DeadRoute
{
    public class Salvage : MonoBehaviour, IInteractable
    {
        public DayManager owner;
        public bool isCore;
        public int amount = 1;
        void Update() => transform.Rotate(0, 90 * Time.deltaTime, 0, Space.World);
        public void Interact(PlayerController player)
        {
            if (!owner || !owner.CanCollect) return;
            if (!owner.Collect(isCore, amount)) return;
            GetComponent<Collider>().enabled = false;
            Destroy(gameObject);
        }
    }
}
