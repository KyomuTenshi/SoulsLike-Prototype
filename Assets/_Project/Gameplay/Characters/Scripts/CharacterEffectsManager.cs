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

        // EP132: эффекты, действующие во времени. Обрабатываются раз в effectTickInterval секунд
        [Header("Timed Effects")]
        public List<CharacterEffect> timedEffects = new List<CharacterEffect>();
        [SerializeField] float effectTickTimer = 0;
        [Tooltip("Секунд между тиками эффектов")]
        public float effectTickInterval = 1;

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

            if (characterStatsManager.isDead)
                return;

            ProcessAllTimedEffects();
            UpdateEffectUI();
        }

        // EP132: эффект, который срабатывает сразу один раз (урон, блок)
        public virtual void ProcessEffectInstantly(CharacterEffect effect)
        {
            if (effect != null)
                effect.ProcessEffect(GetComponent<CharacterManager>());
        }

        // EP132: эффекты, действующие во времени, срабатывают раз в тик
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
        }

        // Полоски эффектов на экране (переопределяется у игрока, если появятся)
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
    }
}
