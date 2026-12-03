using UnityEngine;

namespace SG {
    [CreateAssetMenu(menuName = "Spells/Projectile Spell")]
    public class ProjectileSpell : SpellItem
    {
        [Header("Projectile Damage")]
        public float baseDamage;

        [Header("Projectile Physics")]
        public float projectileForwardVelocity;
        public float projectileUpwardVelocity;
        public float projectileMass;
        public bool isEffectedByGravity;

        [Header("FX Scale")]
        public float warmUpFXScale = 1;

        // Огненный шар компаньона летит в точку захвата цели и наносит урон огнём (как в оригинале у игрока)
        public override void CastByCompanion(CharacterManager caster, Transform castPoint, CharacterManager target)
        {
            if (spellCastFX == null || caster == null)
                return;

            Vector3 spawnPosition = castPoint != null ? castPoint.position : caster.transform.position + Vector3.up * 1.4f;
            Vector3 aimPoint = target != null
                ? (target.lockOnTransform != null ? target.lockOnTransform.position : target.transform.position + Vector3.up)
                : spawnPosition + caster.transform.forward;

            Vector3 direction = aimPoint - spawnPosition;
            if (direction.sqrMagnitude < 0.0001f)
                direction = caster.transform.forward;

            GameObject instantiatedSpellFX = Instantiate(spellCastFX, spawnPosition, Quaternion.LookRotation(direction.normalized));
            SpellDamageCollider spellDamageCollider = instantiatedSpellFX.GetComponent<SpellDamageCollider>();

            if (spellDamageCollider != null)
            {
                spellDamageCollider.physicalDamage = 0;
                spellDamageCollider.fireDamage = Mathf.RoundToInt(baseDamage);
                spellDamageCollider.characterManager = caster;
                spellDamageCollider.teamIDNumber = caster.characterStatsManager != null ? caster.characterStatsManager.teamIDNumber : 0;
                spellDamageCollider.SetCaster(caster.transform);
            }

            Rigidbody rigidBody = instantiatedSpellFX.GetComponent<Rigidbody>();
            if (rigidBody != null)
            {
                rigidBody.useGravity = isEffectedByGravity;
                rigidBody.mass = projectileMass > 0 ? projectileMass : 1;
                rigidBody.linearVelocity = instantiatedSpellFX.transform.forward * projectileForwardVelocity
                    + instantiatedSpellFX.transform.up * projectileUpwardVelocity;
            }
        }
    }
}
