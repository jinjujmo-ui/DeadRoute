using UnityEngine;
using UnityEngine.InputSystem;

namespace DeadRoute
{
    public interface IInteractable { void Interact(PlayerController player); }

    [RequireComponent(typeof(CharacterController), typeof(PlayerCombat), typeof(PlayerHealth))]
    public class PlayerController : MonoBehaviour
    {
        public Camera view;
        public Animator model;
        public CombatCameraMode combatCamera = new CombatCameraMode();
        public bool QuarterView { get; private set; }
        float pendingShot;
        bool fireHeld, reloadPressed;
        [Min(0)] public float walk = 4, run = 7, jumpHeight = 1.4f, sensitivity = .12f;
        [Min(.1f)] public float gravity = 22;
        public bool Paused { get; private set; }
        public bool Aiming { get; private set; }
        public bool InMenu { get; private set; }

        public void ShowMenu(bool show)
        {
            InMenu = show;
            if (show) combat.melee.Cancel();
            ClearInput();
            if (show) Unlock();
            else SetPause(false);
        }

        void ClearInput()
        {
            pendingShot = 0;
            fireHeld = reloadPressed = false;
        }
        internal readonly System.Collections.Generic.List<AlienSpecialAbility> fields = new();
        public float MovementFactor
        {
            get
            {
                float factor = 1;
                foreach (var field in fields) factor = Mathf.Min(factor, field.SlowAt(transform.position));
                return factor;
            }
        }
        CharacterController motor;
        PlayerHealth health;
        PlayerCombat combat;
        float pitch = 9, vertical, shotUntil, reactionStart;
        string state;

        void Awake()
        {
            motor = GetComponent<CharacterController>();
            motor.minMoveDistance = 0;
            health = GetComponent<PlayerHealth>();
            combat = GetComponent<PlayerCombat>();
            health.Hurt += React;
            AudioManager.Ensure(this);
            if (!GetComponent<PlayerAudio>()) gameObject.AddComponent<PlayerAudio>();
        }

        void Start() { if (!InMenu) SetPause(false); }

        bool Finished(string clip, float timeout)
        {
            var pose = model.GetCurrentAnimatorStateInfo(0);
            if (pose.IsName(clip) && !model.IsInTransition(0)) return pose.normalizedTime >= 1;
            return Time.time - reactionStart >= timeout;
        }

        public bool DeathComplete => health.Dead && Finished("Death", 3);
        internal bool Incapacitated => health.Dead || (state == "Hit" && !Finished("Hit", .35f));

        void React()
        {
            reactionStart = Time.time;
            combat.melee.Cancel();
            ClearInput();
            shotUntil = 0;
            Animate(health.Dead ? "Death" : "Hit", true);
            if (health.Dead)
            {
                combat.SetIndoor(true);
                Unlock();
            }
        }

        void Unlock()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void SetPause(bool pause)
        {
            Paused = pause;
            Time.timeScale = pause ? 0 : 1;
            ClearInput();
            UpdateCursor();
        }

        void UpdateCursor()
        {
            if (Paused || InMenu || QuarterView || health.Dead) Unlock();
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void OnDisable()
        {
            if (Paused) Time.timeScale = 1;
            Unlock();
        }

        void Animate(string name, bool restart = false)
        {
            if (!restart && state == name) return;
            state = name;
            model.CrossFadeInFixedTime(name, .06f, 0, 0);
        }

        public bool Indoors { get; private set; }
        public void Relocate(Vector3 position, float yaw, bool inside)
        {
            Indoors = inside;
            // The standalone training range never requests a campaign relocation.
            QuarterView = !inside;
            ClearInput();
            combat.SetIndoor(inside);
            motor.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            motor.enabled = true;
            vertical = 0;
            Aiming = false;
            pitch = inside ? 13 : 9;
            Animate("Idle");
            if (QuarterView) combatCamera.Follow(view, transform, true);
            else
            {
                view.fieldOfView = 65;
                PlaceCamera();
            }
            UpdateCursor();
        }

        void Update()
        {
            if (InMenu) return;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (health.Dead)
            {
                if (!motor.isGrounded) Fall(Vector3.zero);
                return;
            }
            if (keys == null || mouse == null) return;
            if (keys.escapeKey.wasPressedThisFrame) SetPause(!Paused);
            if (Paused) return;
            if (!Indoors && !Incapacitated && !combat.melee.Active &&
                (keys.digit1Key.wasPressedThisFrame || keys.digit2Key.wasPressedThisFrame))
            {
                combat.SwitchMode(keys.digit2Key.wasPressedThisFrame);
                ClearInput();
                shotUntil = 0;
            }
            Aiming = !combat.IsMelee && !QuarterView && !Indoors && mouse.rightButton.isPressed;
            if (!QuarterView)
            {
                Vector2 look = mouse.delta.ReadValue() * sensitivity * (Aiming ? .6f : 1);
                transform.Rotate(0, look.x, 0);
                pitch = Mathf.Clamp(pitch - look.y, -45, 65);
            }
            Vector3 input = new Vector3(keys.dKey.ReadValue() - keys.aKey.ReadValue(), 0,
                keys.wKey.ReadValue() - keys.sKey.ReadValue()).normalized;
            bool fast = !Aiming && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
            if (Grounded())
            {
                vertical = !Indoors && keys.spaceKey.wasPressedThisFrame ? Mathf.Sqrt(2 * gravity * jumpHeight) : -2;
                if (vertical > 0) AudioManager.Play(Cue.Jump, transform.position);
            }
            Vector3 movement = QuarterView ? combatCamera.Move(input) : transform.TransformDirection(input);
            Fall(movement * (fast ? run : walk) * MovementFactor);
            if (QuarterView)
            {
                combatCamera.Follow(view, transform, false);
                combatCamera.Aim(view, transform, mouse.position.ReadValue());
                reloadPressed = !combat.IsMelee && keys.rKey.wasPressedThisFrame;
                fireHeld = mouse.leftButton.isPressed;
                if (!combatCamera.PointerInside) pendingShot = 0;
                else if (mouse.leftButton.wasPressedThisFrame && !Incapacitated && !combat.melee.Active && (combat.IsMelee || (!combat.Reloading && combat.Loaded > 0)))
                    pendingShot = Time.time + Mathf.Clamp(180f / combatCamera.turnSpeed + .04f, .1f, .45f);
            }
            else
            {
                PlaceCamera();
                if (!Indoors) Shoot(keys.rKey.wasPressedThisFrame, mouse.leftButton.isPressed);
            }
            if (!Incapacitated && !combat.melee.Active && Time.time >= shotUntil)
            {
                string idle = combat.IsMelee && !Indoors ? "CombatIdle" : "Idle";
                Animate(!Grounded() ? "Jump" : input == Vector3.zero ? idle : fast ? "Run" : "Walk");
            }

            if (keys.eKey.wasPressedThisFrame)
                foreach (var item in Physics.OverlapSphere(transform.position + Vector3.up, 2))
                    if (item.GetComponentInParent<IInteractable>() is IInteractable action)
                    {
                        action.Interact(this);
                        break;
                    }
        }

        // Resolve the muzzle after the animation has moved the hand for this frame.
        void LateUpdate()
        {
            if (InMenu || Paused || Indoors || Incapacitated) return;
            if (combat.melee.Active) combat.ResolveMelee();
            if (!QuarterView) return;
            bool aligned = Vector3.Dot(transform.forward, combatCamera.Direction) > .985f;
            bool shoot = aligned && combatCamera.PointerInside && (fireHeld || pendingShot > Time.time);
            if (!combat.IsMelee) combat.AlignBlaster(aligned ? combatCamera.Target :
                transform.position + Vector3.up + transform.forward * 30);
            Shoot(reloadPressed, shoot);
            reloadPressed = false;
            if (shoot) pendingShot = 0;
        }

        void Shoot(bool reload, bool fire)
        {
            if (Incapacitated) return;
            if (combat.IsMelee)
            {
                if (fire && combat.melee.Begin()) Animate("MeleeAttack", true);
                return;
            }
            if (!combat.TickAndReport(view, reload, fire)) return;
            shotUntil = Time.time + .18f;
            Animate("Attack", true);
        }

        bool Grounded()
        {
            if (vertical > 0) return false;
            Vector3 bottom = transform.TransformPoint(motor.center) - Vector3.up * (motor.height * .5f - motor.radius);
            return motor.isGrounded || Physics.SphereCast(bottom, motor.radius * .85f, Vector3.down, out _,
                motor.skinWidth + motor.radius * .15f + .04f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        void Fall(Vector3 velocity)
        {
            vertical -= gravity * Time.deltaTime;
            var flags = motor.Move((velocity + Vector3.up * vertical) * Time.deltaTime);
            if ((flags & CollisionFlags.Above) != 0) vertical = 0;
        }

        void PlaceCamera()
        {
            var rotation = transform.rotation * Quaternion.Euler(pitch, 0, 0);
            Vector3 pivot = transform.position + Vector3.up * 1.55f;
            Vector3 offset = rotation * (Indoors ? new Vector3(.38f, .32f, -2.25f) : new Vector3(.65f, .16f, Aiming ? -2 : -3.7f));
            if (Physics.SphereCast(pivot, .22f, offset.normalized, out var hit, offset.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                offset = offset.normalized * Mathf.Max(0, hit.distance - .05f);
            view.transform.SetPositionAndRotation(pivot + offset, rotation);
            view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, Aiming ? 43 : 65, 120 * Time.deltaTime);
        }
    }
}
