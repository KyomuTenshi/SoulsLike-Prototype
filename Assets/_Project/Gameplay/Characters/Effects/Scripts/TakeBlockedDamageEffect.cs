using UnityEngine;

namespace SG {
    // EP135: урон, принятый на блок: поглощение оружием-блоком, расход стамины (пробитие защиты), анимация и звук
    // блока. Стамина, анимация и звук — в CharacterCombatManager.AttemptBlock (EP107), здоровье — TakeDamageAfterBlock.
    public class TakeBlockedDamageEffect : CharacterEffect
    {
        [Header("Character Causing Damage")]
        public CharacterManager characterCausingDamage;
        public DamageCollider attackingWeapon;

        [Header("Damage")]
        public float physicalDamage = 0;
        public float fireDamage = 0;

        [Header("Poise")]
        public float poiseDamage = 0;

        [Header("Animation")]
        public string blockAnimation = "Block Guard";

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
                return;

            if (characterCausingDamage != null)
                stats.lastAttacker = characterCausingDamage;

            CalculateDamage(stats);

            CharacterCombatManager combat = character.characterCombatManager;
            if (combat != null)
                combat.AttemptBlock(attackingWeapon, physicalDamage, fireDamage, DecideBlockAnimationBasedOnPoiseDamage());

            stats.TakeDamageAfterBlock(Mathf.RoundToInt(physicalDamage), Mathf.RoundToInt(fireDamage));

            EnemyManager enemy = character as EnemyManager;
            if (enemy != null && characterCausingDamage != null)
                enemy.NoticeAttacker(characterCausingDamage.characterStatsManager);
        }

        private void CalculateDamage(CharacterStatsManager stats)
        {
            if (characterCausingDamage != null && characterCausingDamage.characterStatsManager != null)
            {
                physicalDamage = physicalDamage * (characterCausingDamage.characterStatsManager.physicalDamagePercentageModifier / 100);
                fireDamage = fireDamage * (characterCausingDamage.characterStatsManager.fireDamagePercentageModifier / 100);
            }

            physicalDamage = physicalDamage - (physicalDamage * stats.blockingPhysicalDamageAbsorption) / 100;
            // В туториале огонь считается, но в TakeDamage после блока передаётся 0 — огонь проходил бы сквозь щит бесплатно
            fireDamage = fireDamage - (fireDamage * stats.blockingFireDamageAbsorption) / 100;
        }

        // В наших паках одна анимация удара по щиту, поэтому при любой силе удара — она
        private string DecideBlockAnimationBasedOnPoiseDamage()
        {
            return blockAnimation;
        }
    }
}
