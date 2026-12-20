using UnityEngine;

namespace DeadRoute
{
    public interface IDamageable { void Damage(int amount); }

    public class PlayerCombat : MonoBehaviour
    {
        [Min(1)] public int damage = 20, capacity = 15;
        [Min(0)] public int reserve = 75;
        [Min(.01f)] public float interval = .22f, reloadSeconds = 1.4f;
        public PlayerMeleeController melee = new PlayerMeleeController();
        public bool IsMelee { get; private set; }
        public Transform muzzle;
        public LineRenderer beam;
        public AudioSource pulse;
        public int Loaded { get; private set; }
        public bool Reloading => finish > 0;
        public float ConfirmUntil { get; private set; }
        float nextShot, finish, hideAt;
        PlayerController player;
        Transform mount;
        const int Mask = Physics.DefaultRaycastLayers & ~(1 << 2);

        void Awake()
        {
            Loaded = capacity;
            player = GetComponent<PlayerController>();
            if (muzzle && muzzle.parent && muzzle.parent.name == "Blaster") mount = muzzle.parent;
        }

        internal void SetIndoor(bool inside)
        {
            melee.Cancel();
            if (mount) mount.gameObject.SetActive(!inside && !IsMelee);
            beam.enabled = false;
        }

        internal void SwitchMode(bool close)
        {
            if (IsMelee == close || melee.Active || player.InMenu || player.Indoors || player.Paused) return;
            IsMelee = close;
            finish = 0;
            SetIndoor(false);
            AudioManager.Play(Cue.Select);
        }

        internal void ResolveMelee()
        {
            if (melee.Evaluate(player.model, transform)) ConfirmUntil = Time.time + .16f;
        }

        internal void AlignBlaster(Vector3 target)
        {
            if (!mount) return;
            // Keep the grip on the firing side even during the inward swing of a run cycle.
            Vector3 grip = transform.InverseTransformPoint(mount.parent.position);
            grip.x = Mathf.Clamp(grip.x, .23f, .43f);
            grip.y = Mathf.Clamp(grip.y, .85f, 1.24f);
            grip.z = Mathf.Clamp(grip.z, .14f, .38f);
            mount.position = transform.TransformPoint(grip);
            mount.rotation = Quaternion.LookRotation(target - mount.position);
            mount.rotation = Quaternion.FromToRotation(mount.forward, target - muzzle.position) * mount.rotation;
        }

        public void Tick(Camera view, bool reload, bool fire)
            => TickAndReport(view, reload, fire);

        internal bool TickAndReport(Camera view, bool reload, bool fire)
        {
            if (IsMelee || (player && (player.Indoors || player.InMenu || player.Paused || player.Incapacitated))) return false;
            if (Reloading && Time.time >= finish)
            {
                int count = Mathf.Min(capacity - Loaded, reserve);
                Loaded += count;
                reserve -= count;
                finish = 0;
                AudioManager.Play(Cue.Loaded,transform.position);
            }
            if (reload && !Reloading && Loaded < capacity && reserve > 0)
            {
                finish = Time.time + reloadSeconds;
                AudioManager.Play(Cue.Reload,transform.position);
            }
            if (fire && Loaded == 0 && !Reloading) AudioManager.Play(Cue.Empty,transform.position);
            if (!fire || Loaded <= 0 || Reloading || Time.time < nextShot) return false;

            Loaded--;
            nextShot = Time.time + interval;
            Vector3 start = muzzle.position;
            if (AudioManager.Current)
            {
                AudioManager.Play(Cue.Shot,start);
            }
            Vector3 end;
            RaycastHit hit;
            if (player && player.QuarterView)
            {
                Vector3 direction = (player.combatCamera.Target - start).normalized;
                // A nearby wall or enemy can be closer than the end of the barrel.
                Vector3 shoulder = transform.position + Vector3.up * (start.y - transform.position.y);
                if (Physics.Linecast(shoulder, start, out hit, Mask, QueryTriggerInteraction.Ignore))
                {
                    end = hit.point;
                    start = end;
                }
                else end = Physics.Raycast(start, direction, out hit, 120, Mask, QueryTriggerInteraction.Ignore)
                    ? hit.point : start + direction * 120;
            }
            else
            {
                Ray ray = view.ViewportPointToRay(new Vector3(.5f, .5f));
                end = Physics.Raycast(ray, out hit, 120, Mask, QueryTriggerInteraction.Ignore)
                    ? hit.point : ray.GetPoint(120);
                if (Physics.Linecast(start, end, out var obstacle, Mask, QueryTriggerInteraction.Ignore))
                {
                    hit = obstacle;
                    end = hit.point;
                }
            }
            if (hit.collider && hit.collider.GetComponentInParent<IDamageable>() is IDamageable target)
            {
                target.Damage(damage);
                if (!(target is AlienAI)) AudioManager.Play(Cue.Wall,hit.point);
                ConfirmUntil = Time.time + .12f;
            }
            else if (hit.collider) AudioManager.Play(Cue.Wall,hit.point);
            beam.SetPosition(0, start);
            beam.SetPosition(1, end);
            beam.enabled = true;
            hideAt = Time.time + .065f;
            return true;
        }

        void LateUpdate()
        {
            if (Time.time >= hideAt) beam.enabled = false;
        }
    }
}
