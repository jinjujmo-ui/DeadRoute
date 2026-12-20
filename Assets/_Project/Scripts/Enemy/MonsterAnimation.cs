using UnityEngine;

namespace DeadRoute
{
    // Each rig has its own controller with the same five state names.
    public sealed class MonsterAnimation : MonoBehaviour
    {
        public Animator animator;
        string current;

        public void Play(string state)
        {
            if (current == state && state != "Hit") return;
            current = state;
            animator.CrossFadeInFixedTime(state, .06f, 0, 0);
        }
    }
}
