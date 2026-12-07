using UnityEngine;

namespace RPG
{
    public class CharacterIdleBreak : MonoBehaviour
    {
        public Animator animator;

        void Start()
        {
            InvokeRepeating("IdleBreakTime", 12, 12);
        }

        void IdleBreakTime()
        {
            animator.SetTrigger("IdleBreak");
        }

    }
}
