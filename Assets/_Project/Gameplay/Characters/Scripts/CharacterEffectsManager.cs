using System.Collections.Generic;
using UnityEngine;

namespace SG {
    public class CharacterEffectsManager : MonoBehaviour
    {
        protected CharacterStatsManager characterStatsManager;

        // EP127: постоянные эффекты (кольца, экипировка). Пока эффект в списке — он действует
        [Header("Static Effects")]
        [SerializeField] List<StaticCharacterEffect> staticCharacterEffects = new List<StaticCharacterEffect>();

        [Header("Damage FX")]
        public GameObject bloodSplatterFX;

        // В туториале protected; здесь public — их назначает менеджер слотов оружия при смене оружия
        [Header("Weapon FX")]
        public WeaponFX rightWeaponFX;
        public WeaponFX leftWeaponFX;

        [Header("Poison")]
        public GameObject defaultPoisonParticleFX;
        // В туториале сначала private, потом public: его удаляет предмет, снимающий отравление
        public GameObject currentPoisonParticleFX;
        public Transform buildUpTransform; //The location build up particle FX will spawn
        public bool isPoisoned;
        public float poisonBuildup = 0; //The build up over time that poisons the player after reaching 100
        public float poisonAmount = 100; //The amount of poison the player has to process before becoming unpoisoned
        // В туториале без значения (0): после первого отравления poisonAmount сбрасывался в 0,
        // и каждое следующее отравление заканчивалось сразу, не нанеся урона.
        public float defaultPoisonAmount = 100; //The default amount of poison a player has to process once they become poisoned
        [Tooltip("Насколько шкала отравления спадает за тик, если её не пополнять")]
        public float poisonBuildUpDecayPerTick = 1;

        // EP132: эффекты, действующие во времени. Обрабатываются раз в effectTickInterval секунд
        [Header("Timed Effects")]
        public List<CharacterEffect> timedEffects = new List<CharacterEffect>();
        [SerializeField] float effectTickTimer = 0;
        [Tooltip("Секунд между тиками эффектов (яд копится и наносит урон раз в тик)")]
        public float effectTickInterval = 1;

        // EP133: частицы активных эффектов
        [Header("Timed Effect Visual FX")]
        public List<GameObject> timedEffectParticles = new List<GameObject>();

        protected virtual void Awake()
        {
            characterStatsManager = GetComponent<CharacterStatsManager>();
        }

        // Эффекты, заданные в инспекторе заранее, применяются при старте.
        // В туториале применяются сами ассеты; здесь — их копии, чтобы игра не меняла файлы эффектов.
        protected virtual void Start()
        {
            List<StaticCharacterEffect> startingEffects = new List<StaticCharacterEffect>(staticCharacterEffects);
            staticCharacterEffects.Clear();

            foreach (StaticCharacterEffect effect in startingEffects)
            {
                if (effect != null)
                    AddStaticEffect(Instantiate(effect));
            }
        }

        public void AddStaticEffect(StaticCharacterEffect effect)
        {
            if (effect == null)
                return;

            CharacterManager character = GetComponent<CharacterManager>();

            // CHECK THE LIST TO MAKE SURE WE DONT ADD A DUPLICATE EFFECT
            for (int i = staticCharacterEffects.Count - 1; i > -1; i--)
            {
                if (staticCharacterEffects[i] != null && staticCharacterEffects[i].effectID == effect.effectID)
                {
                    StaticCharacterEffect staticEffect = staticCharacterEffects[i];
                    // WE REMOVE THE ACTUAL EFFECT FROM OUR CHARACTER
                    staticEffect.RemoveStaticEffect(character);
                    // WE THEN REMOVE THE EFFECT FROM THE LIST OF ACTIVE EFFECTS
                    staticCharacterEffects.RemoveAt(i);
                }
            }

            // WE ADD THE EFFECT TO OUR LIST OF ACTIVE EFFECTS
            staticCharacterEffects.Add(effect);
            // WE ADD THE ACTUAL EFFECT TO OUR CHARACTER
            effect.AddStaticEffect(character);

            // CHECK THE LIST FOR NULL ITEMS AND REMOVE THEM
            staticCharacterEffects.RemoveAll(e => e == null);
        }

        public void RemoveStaticEffect(int effectID)
        {
            CharacterManager character = GetComponent<CharacterManager>();

            for (int i = staticCharacterEffects.Count - 1; i > -1; i--)
            {
                if (staticCharacterEffects[i] != null && staticCharacterEffects[i].effectID == effectID)
                {
                    StaticCharacterEffect staticEffect = staticCharacterEffects[i];
                    staticEffect.RemoveStaticEffect(character);
                    staticCharacterEffects.RemoveAt(i);
                }
            }

            // CHECK THE LIST FOR NULL ITEMS AND REMOVE THEM
            staticCharacterEffects.RemoveAll(e => e == null);
        }

        public virtual void PlayWeaponFX(bool isLeft)
        {
            if (isLeft == false)
            {
                if (rightWeaponFX != null)
                {
                    rightWeaponFX.PlayWeaponFX();
                }
            }
            else
            {
                if (leftWeaponFX != null)
                {
                    leftWeaponFX.PlayWeaponFX();
                }
            }
        }

        public virtual void PlayBloodSplatterFX(Vector3 bloodSplatterLocation)
        {
            if (bloodSplatterFX == null)
                return;

            GameObject blood = Instantiate(bloodSplatterFX, bloodSplatterLocation, Quaternion.identity);
        }

        public virtual void StopWeaponFX()
        {
            if (rightWeaponFX != null)
                rightWeaponFX.StopWeaponFX();

            if (leftWeaponFX != null)
                leftWeaponFX.StopWeaponFX();
        }

        // Вызывается из FixedUpdate менеджера персонажа (PlayerManager, EnemyManager)
        public virtual void HandleAllBuildUpEffects()
        {
            if (characterStatsManager == null)
                return;

            // На мёртвом персонаже эффект яда больше не нужен (в туториале он оставался на трупе)
            if (characterStatsManager.isDead)
            {
                if (isPoisoned || poisonBuildup > 0)
                    CurePoison();
                return;
            }

            ProcessAllTimedEffects();
            UpdateEffectUI();
        }

        // EP132: эффект, который срабатывает сразу один раз (урон, блок)
        public virtual void ProcessEffectInstantly(CharacterEffect effect)
        {
            if (effect != null)
                effect.ProcessEffect(GetComponent<CharacterManager>());
        }

        // EP132: эффекты, действующие во времени (накопление яда, отравление), срабатывают раз в тик
        public virtual void ProcessAllTimedEffects()
        {
            effectTickTimer = effectTickTimer + Time.deltaTime;

            if (effectTickTimer < effectTickInterval)
                return;

            effectTickTimer = 0;
            CharacterManager character = GetComponent<CharacterManager>();

            // Эффект может удалить себя (и другие эффекты) из списка, поэтому проход с конца и с проверкой границ
            for (int i = timedEffects.Count - 1; i > -1; i--)
            {
                if (i >= timedEffects.Count)
                    continue;

                CharacterEffect effect = timedEffects[i];

                if (effect == null)
                {
                    timedEffects.RemoveAt(i);
                    continue;
                }

                effect.ProcessEffect(character);
            }

            // PROCESS BUILD UP DECAY
            ProcessBuildUpDecay();
        }

        // Шкала отравления медленно спадает, если её не пополнять
        protected virtual void ProcessBuildUpDecay()
        {
            if (isPoisoned)
                return;

            if (poisonBuildup > 0 && poisonBuildup < 100)
                poisonBuildup = poisonBuildup - poisonBuildUpDecayPerTick;

            // В туториале шкала могла уйти чуть ниже нуля
            if (poisonBuildup < 0)
                poisonBuildup = 0;
        }

        // Полоски эффектов (у игрока — шкала отравления на экране)
        protected virtual void UpdateEffectUI()
        {

        }

        public bool HasTimedEffect<T>() where T : CharacterEffect
        {
            foreach (CharacterEffect effect in timedEffects)
            {
                if (effect is T)
                    return true;
            }

            return false;
        }

        public void RemoveTimedEffects<T>() where T : CharacterEffect
        {
            timedEffects.RemoveAll(effect => effect == null || effect is T);
        }

        // EP133: частицы эффекта (облачко яда над головой). Каждая помечена своим типом, чтобы её можно было снять
        public virtual void AddTimedEffectParticle(GameObject effectPrefab, EffectParticleType effectType)
        {
            if (effectPrefab == null)
                return;

            // Один эффект каждого типа: повторное отравление не плодит облака
            RemoveTimedEffectParticle(effectType);

            Transform parent = buildUpTransform != null ? buildUpTransform : transform;
            GameObject effectGameObject = Instantiate(effectPrefab, parent);

            EffectParticle particle = effectGameObject.GetComponent<EffectParticle>();
            if (particle == null)
                particle = effectGameObject.AddComponent<EffectParticle>();
            particle.effectType = effectType;

            timedEffectParticles.Add(effectGameObject);

            if (effectType == EffectParticleType.Poison)
                currentPoisonParticleFX = effectGameObject;
        }

        public virtual void RemoveTimedEffectParticle(EffectParticleType effectType)
        {
            for (int i = timedEffectParticles.Count - 1; i > -1; i--)
            {
                GameObject effectGameObject = timedEffectParticles[i];

                if (effectGameObject == null)
                {
                    timedEffectParticles.RemoveAt(i);
                    continue;
                }

                EffectParticle particle = effectGameObject.GetComponent<EffectParticle>();

                if (particle != null && particle.effectType == effectType)
                {
                    Destroy(effectGameObject);
                    timedEffectParticles.RemoveAt(i);
                }
            }

            if (effectType == EffectParticleType.Poison)
                currentPoisonParticleFX = null;
        }

        // Снять отравление и накопленный яд (предмет-лекарство). В туториале это делает сам предмет.
        public virtual void CurePoison()
        {
            poisonBuildup = 0;
            poisonAmount = defaultPoisonAmount;
            isPoisoned = false;
            RemoveTimedEffects<PoisonBuildUpEffect>();
            RemoveTimedEffects<PoisonedEffect>();
            DestroyPoisonParticleFX();
        }

        protected void DestroyPoisonParticleFX()
        {
            RemoveTimedEffectParticle(EffectParticleType.Poison);

            if (currentPoisonParticleFX != null)
            {
                Destroy(currentPoisonParticleFX);
                currentPoisonParticleFX = null;
            }
        }
    }
}
