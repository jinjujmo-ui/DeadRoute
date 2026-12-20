using UnityEngine;

namespace DeadRoute
{
    [System.Serializable]
    public sealed class CombatCameraMode
    {
        [Range(30, 80)] public float pitch = 55;
        [Range(-180, 180)] public float yaw;
        [Min(3)] public float distance = 16;
        [Range(30, 75)] public float fieldOfView = 48;
        [Min(.1f)] public float followSpeed = 14;
        [Min(1)] public float turnSpeed = 1080;
        [Min(.1f)] public float aimHeight = 1;
        [Min(.1f)] public float deadZone = .85f;
        public Vector3 focusOffset = new Vector3(0, .8f, 0);
        public LayerMask enemyLayers = 1 << 6;

        public Vector3 Target { get; private set; }
        public Vector3 Direction { get; private set; }
        public bool PointerInside { get; private set; }
        Vector3 focus;

        public Vector3 Move(Vector3 input) => Quaternion.Euler(0, yaw, 0) * input;

        public void Follow(Camera view, Transform player, bool snap)
        {
            Vector3 center = player.position + focusOffset;
            if (snap)
            {
                focus = center;
                Direction = player.forward;
                PointerInside = false;
                Target = player.position + Vector3.up * aimHeight + Direction * 30;
            }
            else focus = Vector3.Lerp(focus, center, 1 - Mathf.Exp(-followSpeed * Time.deltaTime));

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            view.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
            view.fieldOfView = fieldOfView;
        }

        public void Aim(Camera view, Transform player, Vector2 pointer)
        {
            PointerInside = view.pixelRect.Contains(pointer);
            Vector3 pivot = player.position + Vector3.up * aimHeight;
            Target = pivot + Direction * 30;
            if (PointerInside)
            {
                Ray ray = view.ScreenPointToRay(pointer);
                var plane = new Plane(Vector3.up, pivot);
                if (plane.Raycast(ray, out float distanceToPlane))
                {
                    Vector3 point = ray.GetPoint(distanceToPlane);
                    // A tall target can cover pixels well above the virtual plane.
                    if (Physics.Raycast(ray, out var hit, view.farClipPlane, enemyLayers, QueryTriggerInteraction.Ignore)
                        && hit.collider.GetComponentInParent<IDamageable>() != null)
                        point = hit.point + ray.direction * .05f;

                    Vector3 flat = Vector3.ProjectOnPlane(point - pivot, Vector3.up);
                    if (flat.sqrMagnitude >= deadZone * deadZone)
                    {
                        Direction = flat.normalized;
                        Target = point;
                    }
                }
            }
            player.rotation = Quaternion.RotateTowards(player.rotation, Quaternion.LookRotation(Direction),
                turnSpeed * Time.deltaTime);
        }
    }
}
