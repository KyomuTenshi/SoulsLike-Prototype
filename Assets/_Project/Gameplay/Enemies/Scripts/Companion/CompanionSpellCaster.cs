using System.Collections;
using UnityEngine;

namespace SG {
    // Нет в оригинале: каст заклинаний компаньоном. Анимация заклинания (Spell_Throw_* / Spell_Heal_*),
    // свечение в руке на время замаха, в кадр события SuccessfullyCastSpell — сам каст (снаряд или лечение).
    // Если каст прервали ударом, заклинание не срабатывает.
    public class CompanionSpellCaster : MonoBehaviour
    {
        [Tooltip("Точка, из которой вылетает снаряд (кисть руки). Пусто — перед грудью")]
        public Transform castPoint;
        [Tooltip("Запасной вариант: через сколько секунд сработает заклинание, если в клипе нет события SuccessfullyCastSpell")]
        public float castDelay = 1.5f;
        public float warmUpFXScale = 0.6f;

        EnemyManager enemyManager;
        bool castEventReceived;
        EnemyAnimatorManager animatorManager;
        Coroutine castRoutine;

        void Awake()
        {
            enemyManager = GetComponent<EnemyManager>();
            animatorManager = GetComponentInChildren<EnemyAnimatorManager>();
        }

        public void Cast(SpellItem spell, CharacterManager target)
        {
            if (spell == null || animatorManager == null)
                return;

            if (castRoutine != null)
                StopCoroutine(castRoutine);

            if (!string.IsNullOrEmpty(spell.spellAnimation))
                animatorManager.PlayTargetAnimation(spell.spellAnimation, true);

            castEventReceived = false;
            castRoutine = StartCoroutine(CastAfterDelay(spell, target));
        }

        // Событие клипа SuccessfullyCastSpell (через EnemyAnimatorManager)
        public void OnCastEvent()
        {
            castEventReceived = true;
        }

        IEnumerator CastAfterDelay(SpellItem spell, CharacterManager target)
        {
            GameObject warmUp = null;
            Transform hand = castPoint != null ? castPoint : transform;

            if (spell.spellWarmUpFX != null)
                warmUp = SpellFX.Spawn(spell.spellWarmUpFX, hand.position, hand.rotation, hand, warmUpFXScale);

            // Заклинание срабатывает в кадр события SuccessfullyCastSpell (как у игрока в оригинале)
            float timer = 0f;
            while (!castEventReceived && timer < castDelay)
            {
                timer += Time.deltaTime;

                // Каст прервали (урон, смерть)
                bool interrupted = enemyManager.characterStatsManager.isDead
                    || !animatorManager.anim.GetBool(AnimatorParams.IsInteracting);
                if (interrupted)
                {
                    if (warmUp != null)
                        Destroy(warmUp);
                    castRoutine = null;
                    yield break;
                }

                yield return null;
            }

            if (warmUp != null)
                Destroy(warmUp);

            spell.CastByCompanion(enemyManager, castPoint, target);
            castRoutine = null;
        }
    }
}
