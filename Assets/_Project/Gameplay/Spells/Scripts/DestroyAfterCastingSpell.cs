using UnityEngine;

namespace SG {
    // Висит на эффекте подготовки заклинания (огонь в руке): удаляет его, когда заклинание брошено.
    public class DestroyAfterCastingSpell : MonoBehaviour
    {
        // Каст компаньона удаляет эффект сам (CompanionSpellCaster). Здесь — страховка: действие прервали.
        Animator animator;

        private void Awake()
        {
            animator = GetComponentInParent<Animator>();
        }

        private void Update()
        {
            // В туториале эффект оставался в руке навсегда, если каст прервали уроном или роллом:
            // действие закончилось (isInteracting = false), а заклинание так и не брошено.
            if (animator != null && animator.GetBool(AnimatorParams.IsInteracting) == false)
            {
                Destroy(gameObject);
            }
        }
    }
}
