using UnityEngine;

namespace DeadRoute
{
    // Sweep the whole frame segment, including the player and static cover.
    public sealed class EnergyOrb : MonoBehaviour
    {
        DayManager game;
        Vector3 velocity;
        float expiry;
        int damage;
        public void Launch(DayManager owner, Vector3 direction, float speed, float lifetime, int power)
        {
            game = owner;
            velocity = direction * speed;
            expiry = Time.time + lifetime;
            damage = power;
        }

        void Update()
        {
            if (!game || !game.Fighting || Time.time >= expiry) { Destroy(gameObject); return; }
            var delta = velocity * Time.deltaTime;
            if (Physics.SphereCast(transform.position, .23f, velocity.normalized, out var hit,
                delta.magnitude, 1 | (1 << game.player.gameObject.layer), QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<PlayerController>() == game.player)
                    game.Health.Damage(damage);
                Destroy(gameObject);
                return;
            }
            transform.position += delta;
        }
    }
}
