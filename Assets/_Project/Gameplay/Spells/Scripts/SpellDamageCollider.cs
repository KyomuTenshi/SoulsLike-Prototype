using UnityEngine;

namespace SG {
    // Снаряд заклинания: летит (Rigidbody), при столкновении наносит урон и оставляет эффект взрыва.
    public class SpellDamageCollider : DamageCollider
    {
        public GameObject impactParticles;
        public GameObject projectileParticles;
        public GameObject muzzleParticles;

        [Header("FX Scale")]
        public float projectileFXScale = 0.4f;
        public float impactFXScale = 0.5f;
        public float muzzleFXScale = 0.4f;

        [Header("Lifetime")]
        [Tooltip("Сколько секунд горит огонь на месте попадания")]
        public float impactLifetime = 3f;
        [Tooltip("Через сколько секунд снаряд исчезает, если ни во что не попал")]
        public float maxLifetime = 5f;

        bool hasCollided = false;

        // EP116: снаряд остаётся на своём слое, чтобы сталкиваться со стенами и землёй, и попадает в капсулу персонажа
        protected override bool UsesLimbHitboxes => false;

        CharacterStatsManager spellTarget;
        Rigidbody rigidBody;
        Collider spellCollider;
        Transform caster;

        Vector3 impactNormal; // Used to rotate the impact particles

        // В DamageCollider коллайдер становится выключенным триггером (меч включают события анимации).
        // Снаряд летит сразу и сталкивается физически, поэтому коллайдер включён и не триггер.
        protected override void Awake()
        {
            base.Awake();
            rigidBody = GetComponent<Rigidbody>();
            spellCollider = GetComponent<Collider>();
            spellCollider.isTrigger = false;
            spellCollider.enabled = true;
        }

        // Заклинатель: в него и его коллайдеры снаряд не попадает (шар появляется в руке, внутри его капсулы).
        public void SetCaster(Transform casterTransform)
        {
            caster = casterTransform;

            foreach (Collider casterCollider in caster.GetComponentsInChildren<Collider>(true))
            {
                Physics.IgnoreCollision(spellCollider, casterCollider, true);
            }
        }

        private void Start()
        {
            projectileParticles = SpellFX.Spawn(projectileParticles, transform.position, transform.rotation, transform, projectileFXScale);

            if (muzzleParticles)
            {
                muzzleParticles = SpellFX.Spawn(muzzleParticles, transform.position, transform.rotation, null, muzzleFXScale);
                Destroy(muzzleParticles, 2f); // How long the muzzle particles last
            }

            Destroy(gameObject, maxLifetime);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (hasCollided)
                return;

            if (caster != null && collision.transform.root == caster.root)
                return;

            hasCollided = true;

            spellTarget = collision.transform.GetComponentInParent<CharacterStatsManager>();

            if (spellTarget != null && !spellTarget.isDead && spellTarget.teamIDNumber != teamIDNumber)
            {
                // EP135: урон заклинания — эффект TakeDamageEffect. Снаряд сбивает всегда (как раньше)
                CharacterManager target = spellTarget.GetComponent<CharacterManager>();
                CharacterManager casterCharacter = caster != null ? caster.GetComponentInParent<CharacterManager>() : null;

                if (target != null && target.characterEffectsManager != null)
                {
                    if (characterManager == null)
                        characterManager = casterCharacter;

                    TakeDamageEffect takeDamageEffect = Instantiate(WorldCharacterEffectsManager.Instance.takeDamageEffect);
                    takeDamageEffect.characterCausingDamage = casterCharacter;
                    takeDamageEffect.physicalDamage = physicalDamage;
                    takeDamageEffect.fireDamage = fireDamage;
                    takeDamageEffect.poiseDamage = poiseBreak;
                    takeDamageEffect.poiseIsBroken = true;
                    takeDamageEffect.contactPoint = collision.GetContact(0).point;
                    takeDamageEffect.angleHitFrom = AngleHitFrom(target.transform);
                    target.characterEffectsManager.ProcessEffectInstantly(takeDamageEffect);
                }
            }

            ContactPoint contact = collision.GetContact(0);
            impactNormal = contact.normal;

            GameObject impact = SpellFX.Spawn(impactParticles, contact.point,
                Quaternion.FromToRotation(Vector3.up, impactNormal), null, impactFXScale);

            if (impact != null)
                Destroy(impact, impactLifetime);

            // Снаряд останавливается и исчезает сразу (в туториале — через 5 с, и он мог успеть задеть кого-то ещё).
            if (projectileParticles != null)
                Destroy(projectileParticles);

            rigidBody.linearVelocity = Vector3.zero;
            rigidBody.isKinematic = true;
            spellCollider.enabled = false;
            Destroy(gameObject);
        }
    }
}
