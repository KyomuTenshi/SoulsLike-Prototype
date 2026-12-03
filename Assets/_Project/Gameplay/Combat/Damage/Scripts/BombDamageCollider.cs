using System.Collections.Generic;
using UnityEngine;

namespace SG {
    // Брошенная бомба: взрывается от первого касания, огнём бьёт того, в кого попала, и всех в радиусе
    public class BombDamageCollider : DamageCollider
    {
        [Header("Explosive Damage & Radius")]
        public int explosiveRadius = 1;
        public int explosionDamage;
        public int explosionSplashDamage;
        //magicExplosionDamage
        //lightningExplosionDamage

        public Rigidbody bombRigidBody;
        private bool hasCollided = false;

        // EP116: снаряд остаётся на своём слое, чтобы сталкиваться со стенами и землёй, и попадает в капсулу персонажа
        protected override bool UsesLimbHitboxes => false;
        public GameObject impactParticles;
        public float impactParticlesLifetime = 5;

        [Tooltip("Если бомба ни во что не попала (улетела за край), через сколько секунд её удалить")]
        public float maxLifetime = 10;

        // Без base.Awake(): коллайдер бомбы — не триггер и включён всегда, иначе OnCollisionEnter не сработает
        protected override void Awake()
        {
            damageCollider = GetComponent<Collider>();
            bombRigidBody = GetComponent<Rigidbody>();
        }

        private void Start()
        {
            Destroy(BombRoot(), maxLifetime);
        }

        // Коллайдер бомбы не триггер, но Unity всё равно сообщает ему о касании чужих триггеров
        // (лужа яда, коллайдеры оружия). Удар оружия бомбе не нужен — она взрывается только от столкновения.
        protected override void OnTriggerEnter(Collider collision)
        {
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (hasCollided)
                return;

            hasCollided = true;

            if (impactParticles != null)
            {
                GameObject impact = Instantiate(impactParticles, transform.position, Quaternion.identity);
                Destroy(impact, impactParticlesLifetime);
            }

            Explode();

            // В туториале — collision.transform.GetComponent: при попадании в дочерний коллайдер урона бы не было
            CharacterStatsManager character = collision.transform.GetComponentInParent<CharacterStatsManager>();

            if (character != null && !IsThrower(character))
            {
                DealFireDamage(character, explosionDamage);
            }

            Destroy(BombRoot());
        }

        private void Explode()
        {
            Collider[] characters = Physics.OverlapSphere(transform.position, explosiveRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            // У персонажа несколько коллайдеров: каждого задеваем один раз (в туториале урон шёл за каждый коллайдер)
            HashSet<CharacterStatsManager> damaged = new HashSet<CharacterStatsManager>();

            foreach (Collider objectsInExplosion in characters)
            {
                CharacterStatsManager character = objectsInExplosion.GetComponentInParent<CharacterStatsManager>();

                if (character != null && !IsThrower(character) && damaged.Add(character))
                {
                    DealFireDamage(character, explosionSplashDamage);
                }
            }
        }

        // Своя команда (и сам бросивший) от бомбы не страдает
        private bool IsThrower(CharacterStatsManager character)
        {
            return character.teamIDNumber == teamIDNumber
                || (characterManager != null && character.transform.root == characterManager.transform.root);
        }

        private void DealFireDamage(CharacterStatsManager character, int damage)
        {
            if (character.isDead)
                return;

            CharacterManager target = character.GetComponent<CharacterManager>();

            if (target == null || target.characterEffectsManager == null)
                return;

            // EP135: урон бомбы — тоже эффект. Взрыв сбивает всегда (как раньше); босс не вздрагивает — это решает эффект
            TakeDamageEffect takeDamageEffect = Instantiate(WorldCharacterEffectsManager.Instance.takeDamageEffect);
            takeDamageEffect.characterCausingDamage = characterManager;
            takeDamageEffect.physicalDamage = 0;
            takeDamageEffect.fireDamage = damage;
            takeDamageEffect.poiseIsBroken = true;
            takeDamageEffect.contactPoint = target.transform.position + Vector3.up;
            takeDamageEffect.angleHitFrom = AngleHitFrom(target.transform);
            target.characterEffectsManager.ProcessEffectInstantly(takeDamageEffect);
        }

        // Живая бомба — дочерний объект префаба (как в туториале: Destroy(transform.parent.gameObject))
        private GameObject BombRoot()
        {
            return transform.parent != null ? transform.parent.gameObject : gameObject;
        }
    }
}
