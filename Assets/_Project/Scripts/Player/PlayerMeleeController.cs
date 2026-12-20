using UnityEngine;

namespace DeadRoute
{
    [System.Serializable]
    public sealed class PlayerMeleeController
    {
        [Min(1)] public int damage = 25;
        [Min(.1f)] public float reach = 1.45f, interval = .62f;
        [Range(10,180)] public float arc = 105;
        [Range(.05f,.95f)] public float contact = .54f;
        public bool Active { get; private set; }
        float ready;
        bool resolved;

        internal bool Begin()
        {
            if (Active || Time.time < ready) return false;
            Active = true;
            resolved = false;
            ready = Time.time + interval;
            return true;
        }

        internal void Cancel() => Active = false;

        internal bool Evaluate(Animator model, Transform player)
        {
            if (!Active) return false;
            var pose = model.IsInTransition(0) ? model.GetNextAnimatorStateInfo(0) : model.GetCurrentAnimatorStateInfo(0);
            if (!pose.IsName("MeleeAttack")) { Cancel(); return false; }
            if (pose.normalizedTime >= 1) Active = false;
            if (resolved || pose.normalizedTime < contact) return false;
            resolved = true;

            // Test the nearest visible collider surface, not the monster pivot.
            Vector3 origin = player.position + Vector3.up;
            float nearest = reach * reach;
            float limit = Mathf.Cos(arc * .5f * Mathf.Deg2Rad);
            IDamageable victim = null;
            foreach (var col in Physics.OverlapSphere(origin, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var target = col.GetComponentInParent<IDamageable>();
                if (target == null || col.transform.IsChildOf(player)) continue;
                Vector3 point = col.ClosestPoint(origin);
                float distance = (point-origin).sqrMagnitude;
                Vector3 heading = Vector3.ProjectOnPlane(col.bounds.center-origin, Vector3.up);
                if (distance > nearest || Vector3.Dot(player.forward,heading.normalized) < limit) continue;
                if (Physics.Linecast(origin, point, out var block, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && block.collider.GetComponentInParent<IDamageable>() != target) continue;
                nearest = distance;
                victim = target;
            }
            if (victim == null) return false;
            victim.Damage(damage);
            AudioManager.Play(Cue.Land, origin);
            return true;
        }
    }
}
