using System.Collections.Generic;
using UnityEngine;

namespace SG {
    // EP134: урон как эффект. Всё, что наносит урон (оружие, стрела, бомба, заклинание), собирает этот «пакет»
    // и передаёт его цели: урон, стойкость, анимация по силе и направлению удара, кровь, звук, реакция ИИ.
    // В туториале здесь же заново считается поглощение бронёй; у нас оно и полоски здоровья — в менеджерах здоровья
    // (TakeDamage / TakeDamageNoAnimation), поэтому эффект вызывает их.
    public class TakeDamageEffect : CharacterEffect
    {
        // IF THE DAMAGE IS CAUSED BY A CHARACTER, THEY ARE LISTED HERE
        [Header("Character Causing Damage")]
        public CharacterManager characterCausingDamage;

        [Header("Damage")]
        public float physicalDamage = 0;
        public float fireDamage = 0;

        [Header("Poise")]
        public float poiseDamage = 0;
        // true заранее — удар сбивает в любом случае (заклинание, бомба)
        public bool poiseIsBroken = false;

        [Header("Animation")]
        public bool playDamageAnimation = true;
        public bool manuallySelectDamageAnimation = false;
        public string damageAnimation;

        [Header("SFX")]
        public bool willPlayDamageSFX = true;
        // EXTRA SFX THAT IS PLAYED WHEN THERE IS ELEMENTAL DAMAGE (FIRE, MAGIC, DARKNESS, LIGHTNING)
        public AudioClip elementalDamageSoundSFX;

        [Header("Direction Damage Taken From")]
        public float angleHitFrom;
        public Vector3 contactPoint; // WHERE THE DAMAGE STRIKES THE PLAYER ON THEIR BODY

        public override void ProcessEffect(CharacterManager character)
        {
            base.ProcessEffect(character);

            if (character == null || character.characterStatsManager == null)
                return;

            CharacterStatsManager stats = character.characterStatsManager;

            // IF THE CHARACTER IS DEAD, RETURN WITHOUT RUNNING ANY LOGIC
            if (stats.isDead)
                return;

            // IF THE CHARACTER IS INVULNERABLE, NO DAMAGE IS TAKEN
            if (character.isInvulnerable)
            {
                // Нет в оригинале: удар поймал начало переката игрока — точное уклонение (замедление и контратака)
                if (character.characterCombatManager is PlayerCombatManager playerCombat)
                    playerCombat.TryPerfectDodge(characterCausingDamage);

                return;
            }

            if (characterCausingDamage != null)
                stats.lastAttacker = characterCausingDamage;

            CalculateDamage();
            CalculatePoise(stats);
            PlayBloodSplatter(character);

            int finalPhysicalDamage = Mathf.RoundToInt(physicalDamage);
            int finalFireDamage = Mathf.RoundToInt(fireDamage);

            if (playDamageAnimation && poiseIsBroken && ShouldOverrideCurrentDamageAnimation(character))
            {
                string animation = manuallySelectDamageAnimation && !string.IsNullOrEmpty(damageAnimation)
                    ? damageAnimation
                    : ChooseDamageAnimation(character);

                if (character.characterAnimatorManager != null)
                {
                    character.characterAnimatorManager.lastDamageAnimationPlayed = animation;
                    character.characterAnimatorManager.previousPoiseDamageTaken = poiseDamage;
                }

                stats.TakeDamage(finalPhysicalDamage, finalFireDamage, animation);
            }
            else
            {
                // Стойкости хватило — урон проходит, но персонаж не сбивается с действия
                stats.TakeDamageNoAnimation(finalPhysicalDamage, finalFireDamage);
            }

            PlayDamageSoundFX(character);
            AssignNewAITarget(character);
        }

        // EP126: модификаторы урона того, кто бьёт (кольца, эффекты)
        private void CalculateDamage()
        {
            if (characterCausingDamage == null || characterCausingDamage.characterStatsManager == null)
                return;

            CharacterStatsManager attackerStats = characterCausingDamage.characterStatsManager;
            physicalDamage = physicalDamage * (attackerStats.physicalDamagePercentageModifier / 100);
            fireDamage = fireDamage * (attackerStats.fireDamagePercentageModifier / 100);
        }

        private void CalculatePoise(CharacterStatsManager stats)
        {
            stats.poiseResetTimer = stats.totalPoiseResetTime;
            stats.totalPoiseDefence = stats.totalPoiseDefence - poiseDamage;

            if (stats.totalPoiseDefence <= poiseDamage)
                poiseIsBroken = true;
        }

        // IF WE ARE CURRENTLY PLAYING A DAMAGE ANIMATION THAT IS HEAVY AND A LIGHT ATTACK HITS US
        // WE DO NOT WANT TO PLAY THE LIGHT DAMAGE ANIMATION, WE WANT TO FINISH THE HEAVY ANIMATION
        private bool ShouldOverrideCurrentDamageAnimation(CharacterManager character)
        {
            CharacterAnimatorManager animator = character.characterAnimatorManager;

            if (animator == null)
                return true;

            // IF THE CHARACTER IS INTERACTING && THE PREVIOUS POISE DAMAGE IS ABOVE 0, THEY MUST BE IN A DAMAGE ANIMATION
            // IF THE PREVIOUS POISE IS ABOVE THE CURRENT POISE, RETURN, SO WE DONT CHANGE THE DAMAGE ANIMATION TO A LIGHTER ANIMATION
            if (character.isInteracting && animator.previousPoiseDamageTaken > poiseDamage
                && !string.IsNullOrEmpty(animator.lastDamageAnimationPlayed)
                && animator.anim.GetCurrentAnimatorStateInfo(animator.anim.GetLayerIndex("Override") >= 0 ? animator.anim.GetLayerIndex("Override") : 0).IsName(animator.lastDamageAnimationPlayed))
                return false;

            return true;
        }

        // Направление: угол от взгляда цели к тому, откуда пришёл удар (0 — спереди, ±180 — сзади)
        private string ChooseDamageAnimation(CharacterManager character)
        {
            CharacterAnimatorManager animator = character.characterAnimatorManager;

            if (animator == null)
                return "Damage_01";

            if (angleHitFrom >= -45 && angleHitFrom <= 45)
                return ChooseDamageAnimationForward(animator);
            else if (angleHitFrom >= 135 || angleHitFrom <= -135)
                return ChooseDamageAnimationBackward(animator);
            else if (angleHitFrom > 45)
                return ChooseDamageAnimationRight(animator);
            else
                return ChooseDamageAnimationLeft(animator);
        }

        // POISE BRACKET < 25 SMALL
        // POISE BRACKET 25 - 49 MEDIUM
        // POISE BRACKET 50 - 74 HEAVY
        // POISE BRACKET 75+ COLOSSAL
        private string ChooseDamageAnimationForward(CharacterAnimatorManager animator)
        {
            return animator.GetRandomDamageAnimationFromList(ByPoise(animator.Damage_Animations_Light_Forward, animator.Damage_Animations_Medium_Forward,
                animator.Damage_Animations_Heavy_Forward, animator.Damage_Animations_Colossal_Forward));
        }

        private string ChooseDamageAnimationBackward(CharacterAnimatorManager animator)
        {
            return animator.GetRandomDamageAnimationFromList(ByPoise(animator.Damage_Animations_Light_Backward, animator.Damage_Animations_Medium_Backward,
                animator.Damage_Animations_Heavy_Backward, animator.Damage_Animations_Colossal_Backward));
        }

        private string ChooseDamageAnimationLeft(CharacterAnimatorManager animator)
        {
            return animator.GetRandomDamageAnimationFromList(ByPoise(animator.Damage_Animations_Light_Left, animator.Damage_Animations_Medium_Left,
                animator.Damage_Animations_Heavy_Left, animator.Damage_Animations_Colossal_Left));
        }

        private string ChooseDamageAnimationRight(CharacterAnimatorManager animator)
        {
            return animator.GetRandomDamageAnimationFromList(ByPoise(animator.Damage_Animations_Light_Right, animator.Damage_Animations_Medium_Right,
                animator.Damage_Animations_Heavy_Right, animator.Damage_Animations_Colossal_Right));
        }

        private List<string> ByPoise(List<string> light, List<string> medium, List<string> heavy, List<string> colossal)
        {
            if (poiseDamage < 25)
                return light;
            if (poiseDamage < 50)
                return medium;
            if (poiseDamage < 75)
                return heavy;
            return colossal;
        }

        private void PlayBloodSplatter(CharacterManager character)
        {
            if (character.characterEffectsManager == null)
                return;

            // Точку попадания задаёт оружие. Если не задана — середина персонажа
            Vector3 point = contactPoint != Vector3.zero ? contactPoint : character.transform.position + Vector3.up;
            character.characterEffectsManager.PlayBloodSplatterFX(point);
        }

        // Обычный звук попадания играет менеджер здоровья; здесь — дополнительный звук стихии
        private void PlayDamageSoundFX(CharacterManager character)
        {
            if (!willPlayDamageSFX || fireDamage <= 0 || elementalDamageSoundSFX == null)
                return;

            CharacterSoundFXManager soundFX = character.GetComponent<CharacterSoundFXManager>();
            if (soundFX != null)
                soundFX.PlaySoundFX(elementalDamageSoundSFX);
        }

        // IF THE CHARACTER IS A.I, ASSIGN THEM THE DAMAGING CHARACTER AS A TARGET
        private void AssignNewAITarget(CharacterManager character)
        {
            EnemyManager enemy = character as EnemyManager;

            if (enemy != null && characterCausingDamage != null)
                enemy.NoticeAttacker(characterCausingDamage.characterStatsManager);
        }
    }
}
