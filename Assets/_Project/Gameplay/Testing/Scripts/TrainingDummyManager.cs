using UnityEngine;

namespace SG {
    // Нет в оригинале: манекен для проверки ударов, пока нет врагов с ИИ.
    // Стоит на месте, получает урон, проигрывает реакции на удар и смерть.
    public class TrainingDummyManager : CharacterManager
    {
        Animator anim;

        private void Start()
        {
            anim = GetComponentInChildren<Animator>();
        }

        private void Update()
        {
            // По этому флагу TakeDamageEffect решает, прерывать ли текущую реакцию на удар
            if (anim != null)
                isInteracting = anim.GetBool(AnimatorParams.IsInteracting);
        }
    }
}
