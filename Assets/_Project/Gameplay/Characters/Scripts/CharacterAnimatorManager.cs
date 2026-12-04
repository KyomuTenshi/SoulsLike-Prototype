using System.Collections.Generic;
using UnityEngine;

namespace SG {
    public class CharacterAnimatorManager : MonoBehaviour
    {
        public Animator anim;

        protected CharacterManager characterManager;
        protected CharacterStatsManager characterStatsManager;

        // EP134: анимации урона по силе удара (стойкости, которую он снимает) и направлению.
        // В туториале — по клипу на каждую клетку; в наших паках реакций на удар 6 (Hit_Chest, Hit_Stomach,
        // Hit_Shoulder_L/R, Hit_Head, Hit_Knockback), поэтому некоторые списки повторяются.
        [Header("Damage Animations")]
        public List<string> Damage_Animations_Light_Forward = new List<string> { "Damage_Forward_01" };
        public List<string> Damage_Animations_Light_Backward = new List<string> { "Damage_Back_01" };
        public List<string> Damage_Animations_Light_Left = new List<string> { "Damage_Left_01" };
        public List<string> Damage_Animations_Light_Right = new List<string> { "Damage_Right_01" };

        public List<string> Damage_Animations_Medium_Forward = new List<string> { "Damage_Forward_01", "Damage_Forward_Medium_01" };
        public List<string> Damage_Animations_Medium_Backward = new List<string> { "Damage_Back_01" };
        public List<string> Damage_Animations_Medium_Left = new List<string> { "Damage_Left_01" };
        public List<string> Damage_Animations_Medium_Right = new List<string> { "Damage_Right_01" };

        public List<string> Damage_Animations_Heavy_Forward = new List<string> { "Damage_Forward_Medium_01" };
        public List<string> Damage_Animations_Heavy_Backward = new List<string> { "Damage_Back_01" };
        public List<string> Damage_Animations_Heavy_Left = new List<string> { "Damage_Left_01" };
        public List<string> Damage_Animations_Heavy_Right = new List<string> { "Damage_Right_01" };

        public List<string> Damage_Animations_Colossal_Forward = new List<string> { "Damage_Colossal_01" };
        public List<string> Damage_Animations_Colossal_Backward = new List<string> { "Damage_Back_01" };
        public List<string> Damage_Animations_Colossal_Left = new List<string> { "Damage_Colossal_01" };
        public List<string> Damage_Animations_Colossal_Right = new List<string> { "Damage_Colossal_01" };

        [HideInInspector] public string lastDamageAnimationPlayed;
        // EP134: стойкость, которую снял удар, вызвавший текущую реакцию. Лёгкий удар не прерывает тяжёлую реакцию.
        // В туториале — в CharacterCombatManager (не у каждого персонажа он есть)
        [HideInInspector] public float previousPoiseDamageTaken;

        // Случайная анимация из списка, по возможности не та, что играла в прошлый раз
        public string GetRandomDamageAnimationFromList(List<string> animationList)
        {
            if (animationList == null || animationList.Count == 0)
                return "Damage_01";

            int randomValue = Random.Range(0, animationList.Count);

            if (animationList.Count > 1 && animationList[randomValue] == lastDamageAnimationPlayed)
                randomValue = (randomValue + 1) % animationList.Count;

            return animationList[randomValue];
        }

        // В туториале скрипты переезжают на корень персонажа вместе с Animator. Здесь Animator остался на модели,
        // поэтому менеджеры персонажа ищутся у родителя.
        protected virtual void Awake()
        {
            anim = GetComponent<Animator>();
            characterManager = GetComponentInParent<CharacterManager>();
            characterStatsManager = GetComponentInParent<CharacterStatsManager>();
        }

        // Оставлено для кода, который обращался к CharacterManager до Awake
        protected CharacterManager CharacterManager
        {
            get
            {
                if (characterManager == null)
                    characterManager = GetComponentInParent<CharacterManager>();

                return characterManager;
            }
        }

        // virtual: игрок дополняет вызов своей логикой (PlayerAnimatorManager), а враг использует базовую версию.
        // mirrorAnim: анимация зеркалится (параметр isMirrored в состояниях атак) — например, удар левой рукой
        public virtual void PlayTargetAnimation(string targetAnim, bool isInteracting, bool canRotate = false, bool mirrorAnim = false)
        {
            // Окно комбо закрывается событием DisableCombo в конце клипа атаки. Если атаку прервали (урон),
            // события не было, и canDoCombo оставался бы включённым.
            anim.SetBool(AnimatorParams.CanDoCombo, false);

            // EP139: новое действие нельзя прервать кувырком, пока его не разрешит событие (CloseDamageCollider)
            if (CharacterManager != null)
                CharacterManager.canRoll = !isInteracting;

            anim.applyRootMotion = isInteracting;
            anim.SetBool(AnimatorParams.IsInteracting, isInteracting);
            anim.SetBool(AnimatorParams.IsMirrored, mirrorAnim);
            anim.CrossFade(targetAnim, 0.2f);

            // Удар оружием: разворот к цели и подшаг (CharacterLocomotionManager.StartAttackLunge)
            if (isInteracting && IsWeaponAttackAnimation(targetAnim) && CharacterManager != null)
            {
                CharacterLocomotionManager locomotion = CharacterManager.GetComponent<CharacterLocomotionManager>();
                if (locomotion != null)
                    locomotion.StartAttackLunge();
            }
        }

        // Событие клипа смерти (Death_02). В оригинале — души; здесь враг отдаёт опыт и деньги (EnemyAnimatorManager).
        // У игрока и манекена событие ничего не делает.
        public virtual void AwardSoulsOnDeath()
        {

        }

        // Событие клипов заклинаний (Spell_*): в этот кадр заклинание срабатывает. В оригинале его принимал
        // PlayerAnimatorManager (каст игрока); игрок больше не колдует, здесь событие получает компаньон (EnemyAnimatorManager).
        public virtual void SuccessfullyCastSpell()
        {

        }

        // События клипов пробитой защиты (Idle_Shield_Break) и критического удара (Hit_Knockback, Hit_Stomach).
        // Рипост и критические удары в проект не переносятся — события принимаются и ничего не делают.
        public void EnableCanBeRiposted()
        {

        }

        public void DisableCanBeRiposted()
        {

        }

        public void TakeCriticalDamageAnimationEvent()
        {

        }

        // Нет в туториале: короткая остановка анимации при попадании (hit stop) — удар ощущается весомее
        Coroutine hitStopRoutine;

        public void PlayHitStop(float duration)
        {
            if (anim == null || duration <= 0 || !isActiveAndEnabled)
                return;

            if (hitStopRoutine != null)
                StopCoroutine(hitStopRoutine);

            hitStopRoutine = StartCoroutine(HitStop(duration));
        }

        System.Collections.IEnumerator HitStop(float duration)
        {
            anim.speed = 0.05f;
            yield return new WaitForSecondsRealtime(duration);
            anim.speed = 1;
            hitStopRoutine = null;
        }

        protected virtual void OnDisable()
        {
            if (anim != null)
                anim.speed = 1;
        }

        // Состояния ударов оружием: OH_* и TH_* (кроме замаха заряженного удара и удара в прыжке)
        static bool IsWeaponAttackAnimation(string targetAnim)
        {
            if (string.IsNullOrEmpty(targetAnim))
                return false;

            if (!targetAnim.StartsWith("OH_") && !targetAnim.StartsWith("TH_"))
                return false;

            return !targetAnim.Contains("_Charge_") && !targetAnim.Contains("Jumping") && !targetAnim.Contains("Idle");
        }

        // Анимация поворота: персонажа поворачивает сам клип (root motion), а не код.
        // Флаг isRotatingWithRootMotion сбрасывается в состоянии Empty, когда клип закончился.
        public void PlayTargetAnimationWithRootRotation(string targetAnim, bool isInteracting)
        {
            anim.applyRootMotion = isInteracting;
            anim.SetBool(AnimatorParams.IsRotatingWithRootMotion, true);
            anim.SetBool(AnimatorParams.IsInteracting, isInteracting);
            anim.CrossFade(targetAnim, 0.2f);
        }

        // События поворота в клипах атак (в туториале переехали сюда из Player/EnemyAnimatorManager)
        public virtual void CanRotate()
        {
            anim.SetBool(AnimatorParams.CanRotate, true);
        }

        public virtual void StopRotation()
        {
            anim.SetBool(AnimatorParams.CanRotate, false);
        }

        // События окна комбо в клипах атак. Перенесены из PlayerAnimatorManager, как в туториале:
        // клипы общие, и теперь окно комбо есть и у врага.
        public virtual void EnableCombo()
        {
            anim.SetBool(AnimatorParams.CanDoCombo, true);
        }

        public virtual void DisableCombo()
        {
            anim.SetBool(AnimatorParams.CanDoCombo, false);
        }

        // События клипа Roll: неуязвимость на время переката
        public virtual void EnableIsInvulnerable()
        {
            anim.SetBool(AnimatorParams.IsInvulnerable, true);
        }

        public virtual void DisableIsInvulnerable()
        {
            anim.SetBool(AnimatorParams.IsInvulnerable, false);
        }
    }
}
