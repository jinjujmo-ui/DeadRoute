using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DeadRoute
{
    public class RangeHUD : MonoBehaviour
    {
        public PlayerController player;
        public Transform danger, supply;
        public TMP_Text status, hint, center, title;
        public GameObject curtain;
        PlayerCombat combat;
        PlayerHealth health;

        void Start()
        {
            combat = player.GetComponent<PlayerCombat>();
            health = player.GetComponent<PlayerHealth>();
        }

        void LateUpdate()
        {
            Vector3 pos = player.transform.position;
            Vector3 delta = pos - danger.position;
            bool exposed = Mathf.Abs(delta.x) < 2 && Mathf.Abs(delta.z) < 2 && delta.y < .2f;
            if (exposed) health.Damage(20);
            if (pos.y < -4) health.Damage(health.maximum);
            bool menu = player.Paused || player.DeathComplete;
            curtain.SetActive(menu);
            center.enabled = !menu && !health.Dead;
            center.text = combat.ConfirmUntil > Time.time ? "<color=#FFAB56>x</color>" : "+";
            status.text = $"<color=#66EBD1>HP</color>  {health.Current} / {health.maximum}      " +
                $"<color=#FFBC69>AMMO</color>  {combat.Loaded} / {combat.reserve}    {(combat.IsMelee ? "[2] MELEE" : "[1] RANGED")}";
            hint.text = exposed ? "DANGER  /  Leave the red zone" :
                Vector3.Distance(pos, supply.position) < 2 ? "[E]   Restore health and ammo" :
                combat.IsMelee ? "LMB  Melee    /    [1] Ranged" :
                combat.Reloading ? "Reloading..." : combat.Loaded == 0 ? "[2] Melee    /    [R] Reload    /    Cyan station for supplies" :
                "[2] Melee     LMB Fire     RMB Aim     R  Reload     Shift  Sprint     Space  Jump     Esc  Pause";
            if (!menu) return;
            title.text = health.Dead ? "GAME OVER\n<size=24>Enter   /   Retry</size>" :
                "PAUSED\n<size=24>Esc   /   Resume          Enter   /   Restart</size>";
            if (Keyboard.current == null || !Keyboard.current.enterKey.wasPressedThisFrame) return;
            Time.timeScale = 1;
            var scene = gameObject.scene;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }
    }
}
