using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace SG {
    public class DamageCollider : MonoBehaviour
    {
        // Владелец оружия. Public (как в туториале): бомбе его назначает тот, кто её бросил
        public CharacterManager characterManager;
        protected Collider damageCollider;

        public bool enabledDamageColliderOnStartUp = false;

        [Header("Team I.D")]
        public int teamIDNumber = 0;

        [Header("Poise")]
        public float poiseBreak;
        public float offensivePoiseBonus;

        [Header("Damage")]
        [FormerlySerializedAs("currentWeaponDamage")]
        public int physicalDamage = 25;
        public int fireDamage;

        // EP105: множители лёгкой / тяжёлой атаки применяются только к оружию в руке
        // (стрелы, бомбы и заклинания считают урон сами)
        [Header("Hit Stop")]
        [Tooltip("На сколько секунд замирают бьющий и цель при попадании (0 — выключено)")]
        public float hitStopDuration = 0.06f;

        protected virtual bool UsesAttackTypeModifiers => true;

        // EP116: оружие в руке бьёт только по хитбоксам конечностей (слой Damageable Character), а не по капсуле персонажа.
        // Снаряды (стрелы, заклинания, бомбы) должны сталкиваться со стенами и землёй, поэтому остаются на своём слое.
        protected virtual bool UsesLimbHitboxes => true;

        // Персонажи, уже получившие урон от этого взмаха: клинок задевает несколько конечностей, урон — один раз
        private readonly List<CharacterManager> charactersDamagedDuringThisCalculation = new List<CharacterManager>();
        protected int damageableCharacterLayer = -1;

        protected virtual void Awake()
        {
            damageCollider = GetComponent<Collider>();
            damageCollider.isTrigger = true;
            damageCollider.enabled = enabledDamageColliderOnStartUp;

            // В туториале слой Damage Collider ставится в префабе каждого оружия вручную; здесь — при появлении оружия.
            // Пока слоёв нет (Build Limb Hitboxes не запускали), оружие бьёт по капсуле персонажа, как раньше.
            damageableCharacterLayer = LayerMask.NameToLayer("Damageable Character");
            int damageColliderLayer = LayerMask.NameToLayer("Damage Collider");

            if (UsesLimbHitboxes && damageColliderLayer >= 0)
                gameObject.layer = damageColliderLayer;
        }

        // Шлейф NieR на модели оружия: светится, пока открыт коллайдер удара
        NieRWeaponTrail weaponTrail;
        bool weaponTrailSearched;

        NieRWeaponTrail WeaponTrail
        {
            get
            {
                if (!weaponTrailSearched)
                {
                    weaponTrail = GetComponentInParent<NieRWeaponTrail>();
                    weaponTrailSearched = weaponTrail != null;
                }
                return weaponTrail;
            }
        }

        public void EnableDamageCollider()
        {
            charactersDamagedDuringThisCalculation.Clear();
            damageCollider.enabled = true;

            if (WeaponTrail != null)
                WeaponTrail.Begin();
        }

        public void DisableDamageCollider()
        {
            charactersDamagedDuringThisCalculation.Clear();
            damageCollider.enabled = false;

            if (WeaponTrail != null)
                WeaponTrail.End();
        }

        protected virtual void OnTriggerEnter(Collider collision)
        {
            // Оружие — дочерний объект персонажа: без этой проверки враг (или игрок) ранил бы сам себя.
            if (collision.transform.root == transform.root)
                return;

            // Владелец оружия ищется здесь, а не в Awake (как в туториале): модель оружия создаётся Instantiate
            // и только потом становится дочерней у руки, поэтому в Awake родителя ещё нет.
            if (characterManager == null)
                characterManager = GetComponentInParent<CharacterManager>();

            // EP105: урон с учётом типа атаки
            int physicalDamageToDeal = physicalDamage;
            int fireDamageToDeal = fireDamage;
            float poiseBreakToDeal = poiseBreak;
            ApplyAttackModifiers(ref physicalDamageToDeal, ref fireDamageToDeal);

            CharacterStatsManager targetStats = collision.GetComponentInParent<CharacterStatsManager>();
            CharacterManager targetCharacterManager = collision.GetComponentInParent<CharacterManager>();

            // EP116: оружие в руке засчитывает только касание хитбокса конечности. Другие коллайдеры персонажа
            // (щит, модель оружия на слое Default) урона не дают.
            if (UsesLimbHitboxes && damageableCharacterLayer >= 0 && collision.gameObject.layer != damageableCharacterLayer)
            {
                targetStats = null;
                targetCharacterManager = null;
            }

            if (targetCharacterManager != null)
            {
                // Клинок прошёл через руку и туловище — урон один раз за взмах
                if (charactersDamagedDuringThisCalculation.Contains(targetCharacterManager))
                    return;

                charactersDamagedDuringThisCalculation.Add(targetCharacterManager);
            }

            // Свою команду не ранит
            if (targetStats != null && targetStats.teamIDNumber == teamIDNumber)
                return;

            // Хитбоксы остаются и у мёртвых: по телу больше не бьём (ни крови, ни урона)
            if (targetStats != null && targetStats.isDead)
                return;

            // EP107: блок без коллайдера щита. Удар принят на блок, если цель держит щит и атакующий у неё спереди.
            // EP135: сам блок (поглощение, анимация, звук) — эффект TakeBlockedDamageEffect
            if (targetCharacterManager != null && targetCharacterManager.isBlocking && targetStats != null
                && targetCharacterManager.characterEffectsManager != null)
            {
                Vector3 attackerPosition = characterManager != null ? characterManager.transform.position : transform.position;
                Vector3 directionFromTargetToAttacker = attackerPosition - targetCharacterManager.transform.position;
                directionFromTargetToAttacker.y = 0;
                float dotValueFromTargetToAttacker = Vector3.Dot(directionFromTargetToAttacker.normalized, targetCharacterManager.transform.forward);

                if (targetCharacterManager.characterCombatManager != null && dotValueFromTargetToAttacker > 0.3f)
                {
                    TakeBlockedDamageEffect takeBlockedDamage = Instantiate(WorldCharacterEffectsManager.Instance.takeBlockedDamageEffect);
                    takeBlockedDamage.characterCausingDamage = characterManager;
                    takeBlockedDamage.attackingWeapon = this;
                    takeBlockedDamage.physicalDamage = physicalDamageToDeal;
                    takeBlockedDamage.fireDamage = fireDamageToDeal;
                    takeBlockedDamage.poiseDamage = poiseBreakToDeal;
                    targetCharacterManager.characterEffectsManager.ProcessEffectInstantly(takeBlockedDamage);

                    // В туториале удар после блока мог задеть персонажа ещё раз другим коллайдером.
                    DisableDamageCollider();
                    return;
                }
            }

            // EP134: урон — эффект TakeDamageEffect (стойкость, анимация по силе и направлению удара, кровь).
            // Хитбокс — дочерний объект кости, поэтому персонаж берётся из родителей.
            if (targetCharacterManager != null && targetStats != null && targetCharacterManager.characterEffectsManager != null)
            {
                TakeDamageEffect takeDamageEffect = Instantiate(WorldCharacterEffectsManager.Instance.takeDamageEffect);
                takeDamageEffect.characterCausingDamage = characterManager;
                takeDamageEffect.physicalDamage = physicalDamageToDeal;
                takeDamageEffect.fireDamage = fireDamageToDeal;
                takeDamageEffect.poiseDamage = poiseBreakToDeal;
                // Кровь появляется там, где клинок первым коснулся коллайдера цели
                takeDamageEffect.contactPoint = collision.ClosestPoint(damageCollider.bounds.center);
                takeDamageEffect.angleHitFrom = AngleHitFrom(targetCharacterManager.transform);
                targetCharacterManager.characterEffectsManager.ProcessEffectInstantly(takeDamageEffect);

                // Удар оружием в руке: короткая остановка у бьющего и у цели (стоп-кадр, hit stop)
                if (UsesAttackTypeModifiers)
                {
                    if (characterManager != null && characterManager.characterAnimatorManager != null)
                        characterManager.characterAnimatorManager.PlayHitStop(hitStopDuration);

                    if (targetCharacterManager.characterAnimatorManager != null)
                        targetCharacterManager.characterAnimatorManager.PlayHitStop(hitStopDuration * 1.3f);
                }
            }
        }

        // EP105: лёгкая атака — множитель лёгкой атаки оружия, тяжёлая — тяжёлой. В туториале считается в DealDamage.
        protected void ApplyAttackModifiers(ref int physical, ref int fire)
        {
            if (!UsesAttackTypeModifiers || characterManager == null)
                return;

            float modifier = 1;
            CharacterCombatManager attackerCombat = characterManager.GetComponent<CharacterCombatManager>();
            WeaponItem weapon = attackerCombat != null ? attackerCombat.WeaponInUse() : null;

            if (weapon != null)
            {
                modifier = attackerCombat.currentAttackType == AttackType.heavy
                    ? weapon.heavyAttackDamageModifier
                    : weapon.lightAttackDamageModifier;
            }

            // Контратака после точного уклонения (NieR) бьёт сильнее
            if (characterManager.characterCombatManager is PlayerCombatManager playerCombat)
                modifier = modifier * playerCombat.ConsumeCounterMultiplier();

            // EP102: удар с полным зарядом бьёт вдвое сильнее
            if (characterManager.isPerformingFullyChargedAttack)
                modifier = modifier * 2;

            physical = Mathf.RoundToInt(physical * modifier);
            fire = Mathf.RoundToInt(fire * modifier);
        }

        // Откуда пришёл удар: угол между взглядом цели и направлением на атакующего (0 — спереди, ±180 — сзади).
        // В туториале угол считается между направлениями взгляда цели и атакующего (SignedAngle двух forward),
        // поэтому удар сбоку от того, кто смотрит в ту же сторону, засчитывался как удар в спину.
        protected float AngleHitFrom(Transform target)
        {
            Vector3 attackerPosition = characterManager != null ? characterManager.transform.position : transform.position;
            Vector3 directionToAttacker = attackerPosition - target.position;
            directionToAttacker.y = 0;

            if (directionToAttacker.sqrMagnitude < 0.0001f)
                return 0;

            return Vector3.SignedAngle(target.forward, directionToAttacker, Vector3.up);
        }
    }
}
