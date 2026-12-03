using System;
using System.Collections;
using UnityEngine;

namespace SG {
    // EP105: наследник CharacterCombatManager (тип атаки)
    public class PlayerCombatManager : CharacterCombatManager
    {
        // Атаки перенесены в действия предметов (Gameplay/Items/Actions):
        // оружие само знает, что делать по каждой кнопке (WeaponItem → Item Actions).

        // Нет в оригинале: точное уклонение в духе NieR. Если удар врага приходит в первые доли секунды
        // переката или шага назад, время замедляется, а следующий удар игрока — контратака с повышенным уроном.
        [Header("Perfect Dodge")]
        [Tooltip("Сколько секунд от начала переката удар врага считается «точно пойманным»")]
        public float perfectDodgeWindow = 0.25f;
        [Tooltip("Скорость времени во время замедления")]
        [Range(0.05f, 1f)] public float perfectDodgeTimeScale = 0.25f;
        [Tooltip("Сколько длится замедление, секунд реального времени")]
        public float perfectDodgeSlowDuration = 1.2f;
        [Tooltip("Сколько секунд (реальных) после уклонения действует контратака")]
        public float counterWindow = 1.6f;
        [Tooltip("Множитель урона контратаки")]
        public float counterDamageMultiplier = 1.5f;

        public static event Action<PlayerCombatManager> PerfectDodgeTriggered;

        float dodgeStartTime = -10f;
        float counterUntil = -10f;
        Coroutine slowMotionRoutine;
        float baseFixedDeltaTime;

        public bool IsCounterReady => Time.unscaledTime <= counterUntil;

        protected override void Awake()
        {
            base.Awake();
            baseFixedDeltaTime = Time.fixedDeltaTime;
        }

        // Перекат или шаг назад начался (PlayerLocomotionManager)
        public void OnDodgeStarted()
        {
            dodgeStartTime = Time.time;
        }

        // TakeDamageEffect: удар пришёлся на неуязвимость переката. true — уклонение засчитано как точное.
        public bool TryPerfectDodge(CharacterManager attacker)
        {
            if (attacker == null || Time.time - dodgeStartTime > perfectDodgeWindow)
                return false;

            // Одно уклонение — одно замедление
            dodgeStartTime = -10f;
            counterUntil = Time.unscaledTime + counterWindow;

            if (slowMotionRoutine != null)
                StopCoroutine(slowMotionRoutine);
            slowMotionRoutine = StartCoroutine(SlowMotion());

            PerfectDodgeTriggered?.Invoke(this);
            return true;
        }

        // Контратака забирает бонус: множитель для DamageCollider
        public float ConsumeCounterMultiplier()
        {
            if (!IsCounterReady)
                return 1f;

            counterUntil = -10f;
            return counterDamageMultiplier;
        }

        IEnumerator SlowMotion()
        {
            Time.timeScale = perfectDodgeTimeScale;
            Time.fixedDeltaTime = baseFixedDeltaTime * perfectDodgeTimeScale;
            yield return new WaitForSecondsRealtime(perfectDodgeSlowDuration);
            RestoreTime();
            slowMotionRoutine = null;
        }

        void RestoreTime()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = baseFixedDeltaTime;
        }

        void OnDisable()
        {
            if (slowMotionRoutine != null)
                RestoreTime();
        }
    }
}
