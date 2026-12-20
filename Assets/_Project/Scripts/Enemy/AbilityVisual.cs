using UnityEngine;

namespace DeadRoute
{
    // Visuals never participate in navigation, hit tests or projectile collision.
    internal static class AbilityVisual
    {
        public static Transform Shape(DayManager game, PrimitiveType type, Vector3 at,
            Vector3 size, Color color, GameObject custom = null)
        {
            var obj = custom ? Object.Instantiate(custom) : GameObject.CreatePrimitive(type);
            obj.name = "Alien telegraph";
            foreach (var c in obj.GetComponentsInChildren<Collider>()) c.enabled = false;
            obj.transform.position = at;
            obj.transform.localScale = size;
            if (!custom)
            {
                var renderer = obj.GetComponent<Renderer>();
                renderer.sharedMaterial = game.glow;
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", color);
                block.SetColor("_Color", color);
                renderer.SetPropertyBlock(block);
            }
            return obj.transform;
        }
    }
}
