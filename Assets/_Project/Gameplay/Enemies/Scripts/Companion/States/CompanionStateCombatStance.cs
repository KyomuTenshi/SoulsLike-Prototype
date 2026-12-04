using UnityEngine;

namespace SG {
    // EP119: боевая стойка союзника. В оригинале он дерётся как гуманоид (меч, блок, уклонение);
    // здесь компаньон сражается только магией, как спутники в NieR: держит дистанцию, бросает огненные шары
    // в цель и лечит хозяина, когда у того мало здоровья. Если хозяин ушёл дальше поводка — бежит за ним.
    public class CompanionStateCombatStance : CombatStanceStateHumanoid
    {
        public CompanionStateFollowHost followHostState;

        [Header("Magic")]
        public ProjectileSpell attackSpell;
        public HealingSpell healSpell;
        [Tooltip("Секунд между огненными шарами")]
        public float castCooldown = 3f;
        [Tooltip("Секунд между лечениями")]
        public float healCooldown = 12f;
        [Tooltip("Лечить хозяина, когда здоровья меньше этой доли")]
        [Range(0f, 1f)] public float healBelowHealth = 0.5f;

        [Header("Distance")]
        [Tooltip("На каком расстоянии от цели компаньон колдует")]
        public float preferredDistance = 6f;
        public float distanceTolerance = 1.5f;
        [Tooltip("Насколько точно нужно смотреть на цель, чтобы бросить шар, градусы")]
        public float castAngle = 25f;

        float nextCastTime;
        float nextHealTime;

        public override State Tick(EnemyManager enemy, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            Animator anim = enemyAnimatorManager.anim;

            if (enemy.companion != null && enemy.distanceFromCompanion > enemy.maxDistanceFromCompanion)
            {
                ResetStateFlags(enemy);
                return followHostState;
            }

            if (enemy.currentTarget == null || enemy.currentTarget.isDead)
            {
                enemy.currentTarget = null;
                anim.SetFloat(AnimatorParams.Vertical, 0);
                anim.SetFloat(AnimatorParams.Horizontal, 0);
                return idleState;
            }

            if (enemy.isInteracting)
            {
                anim.SetFloat(AnimatorParams.Vertical, 0);
                anim.SetFloat(AnimatorParams.Horizontal, 0);
                return this;
            }

            CompanionSpellCaster caster = enemy.GetComponent<CompanionSpellCaster>();

            // Хозяину плохо — сначала лечение
            CharacterStatsManager hostStats = enemy.companion != null ? enemy.companion.characterStatsManager : null;
            if (caster != null && healSpell != null && hostStats != null && !hostStats.isDead && Time.time >= nextHealTime
                && hostStats.maxHealth > 0 && (float)hostStats.currentHealth / hostStats.maxHealth < healBelowHealth)
            {
                nextHealTime = Time.time + healCooldown;
                caster.Cast(healSpell, enemy.companion);
                return this;
            }

            Vector3 toTarget = enemy.currentTarget.transform.position - enemy.transform.position;
            toTarget.y = 0;
            float distanceFromTarget = toTarget.magnitude;

            if (distanceFromTarget > enemy.maximumAggroRadius + distanceTolerance)
                return pursueTargetState;

            // Лицом к цели
            if (toTarget.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(toTarget.normalized);
                enemy.transform.rotation = Quaternion.Slerp(enemy.transform.rotation, targetRotation, enemy.rotationSpeed * Time.deltaTime);
            }

            // Держит дистанцию: подходит, отступает или медленно обходит цель
            float vertical = 0f;
            if (distanceFromTarget > preferredDistance + distanceTolerance)
                vertical = 1f;
            else if (distanceFromTarget < preferredDistance - distanceTolerance)
                vertical = -0.6f;

            anim.SetFloat(AnimatorParams.Vertical, vertical, 0.2f, Time.deltaTime);
            anim.SetFloat(AnimatorParams.Horizontal, vertical == 0f ? 0.4f : 0f, 0.2f, Time.deltaTime);

            float angle = Vector3.Angle(enemy.transform.forward, toTarget);
            if (caster != null && attackSpell != null && Time.time >= nextCastTime && angle <= castAngle)
            {
                nextCastTime = Time.time + castCooldown;
                anim.SetFloat(AnimatorParams.Vertical, 0);
                anim.SetFloat(AnimatorParams.Horizontal, 0);
                caster.Cast(attackSpell, enemy.currentTarget.GetComponent<CharacterManager>());
            }

            return this;
        }
    }
}
