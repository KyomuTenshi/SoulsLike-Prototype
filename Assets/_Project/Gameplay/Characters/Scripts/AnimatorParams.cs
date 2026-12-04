using UnityEngine;

namespace SG
{
    // Хэши параметров аниматора: строковые SetFloat/SetBool каждый вызов заново считают хэш имени
    public static class AnimatorParams
    {
        public static readonly int Horizontal = Animator.StringToHash("Horizontal");
        public static readonly int Vertical = Animator.StringToHash("Vertical");
        public static readonly int CanDoCombo = Animator.StringToHash("canDoCombo");
        public static readonly int CanRotate = Animator.StringToHash("canRotate");
        public static readonly int IsAttacking = Animator.StringToHash("isAttacking");
        public static readonly int IsBlocking = Animator.StringToHash("isBlocking");
        public static readonly int IsChargingAttack = Animator.StringToHash("isChargingAttack");
        public static readonly int IsInAir = Animator.StringToHash("isInAir");
        public static readonly int IsInteracting = Animator.StringToHash("isInteracting");
        public static readonly int IsInvulnerable = Animator.StringToHash("isInvulnerable");
        public static readonly int IsMirrored = Animator.StringToHash("isMirrored");
        public static readonly int IsPerformingFullyChargedAttack = Animator.StringToHash("isPerformingFullyChargedAttack");
        public static readonly int IsPhaseShifting = Animator.StringToHash("isPhaseShifting");
        public static readonly int IsRotatingWithRootMotion = Animator.StringToHash("isRotatingWithRootMotion");
        public static readonly int IsUsingLeftHand = Animator.StringToHash("isUsingLeftHand");
        public static readonly int IsUsingRightHand = Animator.StringToHash("isUsingRightHand");
    }
}
