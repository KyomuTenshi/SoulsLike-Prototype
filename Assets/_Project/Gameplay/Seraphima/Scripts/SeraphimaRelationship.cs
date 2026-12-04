using System;
using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

namespace SG {
    public enum RelationshipTier { Hostile, Wary, Trusting, Devoted }

    // Серафима: её отношение к Эйдену (игроку), от -100 до 100.
    // Меняется выборами в диалогах (<<change_trust N>>) и тем, сколько убивает игрок.
    public class SeraphimaRelationship : MonoBehaviour
    {
        [SerializeField] float startTrust = 0f;

        [Header("Пороги")]
        [Tooltip("С какого отношения Серафима лечит Эйдена")]
        [SerializeField] float healTrust = 20f;
        [Tooltip("Ниже этого отношения Серафима не помогает в бою совсем: не бьёт, не защищает, не лечит")]
        [SerializeField] float helpTrust = -30f;
        [Tooltip("При этом отношении (и ниже) она улетает от Эйдена и держится далеко")]
        [SerializeField] float abandonTrust = -100f;

        [Header("Убийства Эйдена")]
        [Tooltip("Сколько отношения теряется за каждое убийство игроком")]
        [SerializeField] float perAidenKill = -3f;
        [Tooltip("Сколько убийств подряд считается резнёй")]
        [SerializeField] int spreeKills = 3;
        [Tooltip("За сколько секунд нужно убить spreeKills врагов")]
        [SerializeField] float spreeWindow = 15f;
        [SerializeField] float spreePenalty = -10f;
        [SerializeField] float spreeCooldown = 30f;

        [Header("Ссылки")]
        [SerializeField] SeraphimaVoice voice;
        [Tooltip("Игрок (Эйден). Пусто — найдётся сам")]
        [SerializeField] PlayerManager aiden;

        static SeraphimaRelationship instance;

        public float Trust { get; private set; }
        public int AidenKills { get; private set; }
        public event Action<float> Changed;

        readonly Queue<float> recentKills = new Queue<float>();
        float nextSpreeAllowed;

        public RelationshipTier Tier =>
            Trust < -30f ? RelationshipTier.Hostile :
            Trust < 10f  ? RelationshipTier.Wary :
            Trust < 40f  ? RelationshipTier.Trusting :
                           RelationshipTier.Devoted;

        // Насколько охотно она помогает: 0.4 при -100, 1.3 при +100
        public float Helpfulness => Mathf.Lerp(0.4f, 1.3f, (Trust + 100f) / 200f);

        public float HealTrust => healTrust;
        public bool CanHeal => Trust >= healTrust;
        public float HelpTrust => helpTrust;
        public float AbandonTrust => abandonTrust;
        public bool CanHelp => Trust >= helpTrust;
        public bool Abandoned => Trust <= abandonTrust;

        void Awake()
        {
            instance = this;
            Trust = startTrust;
            if (aiden == null)
                aiden = FindAnyObjectByType<PlayerManager>();
        }

        void OnEnable()  => CharacterStatsManager.Died += OnCharacterDied;
        void OnDisable() => CharacterStatsManager.Died -= OnCharacterDied;

        public void Change(float delta)
        {
            Trust = Mathf.Clamp(Trust + delta, -100f, 100f);
            Changed?.Invoke(Trust);

        }

        static bool Crossed(float before, float after, float threshold, bool up) =>
            up ? before < threshold && after >= threshold
               : before >= threshold && after < threshold;

        void OnCharacterDied(CharacterStatsManager victim, CharacterManager killer)
        {
            // Считаются только враги, добитые самим игроком (не Серафимой, не ядом без удара)
            if (aiden == null || killer != aiden)
                return;
            if (victim == null || victim.teamIDNumber == aiden.characterStatsManager.teamIDNumber)
                return;

            AidenKills++;
            Change(perAidenKill);

            float now = Time.time;
            recentKills.Enqueue(now);
            while (recentKills.Count > 0 && now - recentKills.Peek() > spreeWindow)
                recentKills.Dequeue();

            if (recentKills.Count >= spreeKills && now >= nextSpreeAllowed)
            {
                nextSpreeAllowed = now + spreeCooldown;
                recentKills.Clear();
                Change(spreePenalty);
                if (voice != null)
                    voice.BarkNode("Seraphima_TooMuchKilling", true);
            }
        }

        // ---------- Для сценариста (Yarn) ----------

        // <<change_trust 5>> или <<change_trust -5>>
        [YarnCommand("change_trust")]
        public static void YarnChangeTrust(float delta)
        {
            if (instance != null)
                instance.Change(delta);
        }

        // <<if trust() >= 10>>
        [YarnFunction("trust")]
        public static float YarnGetTrust() => instance != null ? instance.Trust : 0f;

        // <<if aiden_kills() > 5>>
        [YarnFunction("aiden_kills")]
        public static int YarnGetKills() => instance != null ? instance.AidenKills : 0;
    }
}
