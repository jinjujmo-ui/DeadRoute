using UnityEngine;

namespace DeadRoute
{
    public class SupplyStation : MonoBehaviour, IInteractable
    {
        public void Interact(PlayerController player)
        {
            player.GetComponent<PlayerHealth>().Heal(100);
            var combat = player.GetComponent<PlayerCombat>();
            combat.reserve = Mathf.Max(combat.reserve, 75);
        }
    }
}
