using UnityEngine;

namespace SG {
    // Житель деревни: подойти и нажать E — начнётся разговор (узел dialogueNode из Village.yarn).
    // Во время разговора житель поворачивается к Эйдену, после — возвращается к прежнему направлению.
    // Когда Эйден проходит мимо, житель бросает короткую фразу (сбоку экрана, с голосом, если он есть).
    // После разговора (переменная Yarn talkedVariable = true) фразы берутся из barksAfterTalk.
    public class VillagerInteractable : Interactable
    {
        [Tooltip("Узел Yarn, с которого начинается разговор")]
        public string dialogueNode;
        [Tooltip("Имя для подсказки «Поговорить: ...»")]
        public string displayName;
        [Tooltip("Объект, который поворачивается к собеседнику (пусто — этот же)")]
        public Transform body;
        public float turnSpeed = 6f;

        [Header("Реплики на ходу")]
        public string[] barks = new string[0];
        public AudioClip[] barkClips = new AudioClip[0];
        public string[] barksAfterTalk = new string[0];
        public AudioClip[] barkAfterTalkClips = new AudioClip[0];
        [Tooltip("Переменная Yarn: после разговора (true) — фразы из barksAfterTalk")]
        public string talkedVariable;
        public Color barkColor = Color.white;
        public float barkRadius = 5f;
        [Tooltip("Не чаще, чем раз в столько секунд")]
        public float barkCooldown = 12f;
        [Tooltip("Если Эйден стоит рядом, повторить через столько секунд")]
        public float lingerRepeat = 25f;

        // Двое жителей не говорят одновременно
        static float lastAnyBarkTime = -100f;
        const float GlobalBarkGap = 2.5f;

        Quaternion restRotation;
        Transform lookTarget;
        Transform player;
        AudioSource voice;
        bool wasNear, pending;
        float lastBarkTime = -100f;
        int lastIndex = -1;

        void Awake()
        {
            if (body == null)
                body = transform;
            restRotation = body.rotation;
            interactableText = "Поговорить: " + displayName;

            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0.75f;
            voice.minDistance = 3f;
            voice.maxDistance = 18f;
            voice.rolloffMode = AudioRolloffMode.Linear;
        }

        public override void Interact(PlayerManager playerManager)
        {
            if (VillageDialogue.Instance != null)
                VillageDialogue.Instance.Talk(this, playerManager);
        }

        public void LookAt(Transform target) => lookTarget = target;

        void Update()
        {
            Quaternion goal = restRotation;
            if (lookTarget != null)
            {
                Vector3 dir = lookTarget.position - body.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                    goal = Quaternion.LookRotation(dir);
            }
            body.rotation = Quaternion.Slerp(body.rotation, goal, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));

            UpdateBarks();
        }

        void UpdateBarks()
        {
            if (barks.Length == 0 && barksAfterTalk.Length == 0)
                return;
            if (player == null)
            {
                PlayerManager pm = FindFirstObjectByType<PlayerManager>();
                if (pm == null)
                    return;
                player = pm.transform;
            }

            // Static переживает перезапуск Play без перезагрузки домена, а Time.time — нет
            if (lastAnyBarkTime > Time.time)
                lastAnyBarkTime = -100f;
            bool talking = VillageDialogue.Instance != null && VillageDialogue.Instance.IsTalking;
            bool near = (player.position - transform.position).sqrMagnitude < barkRadius * barkRadius;
            if (near && !wasNear)
                pending = true;
            if (!near)
                pending = false;
            if (near && !talking && Time.time - lastBarkTime > lingerRepeat)
                pending = true;
            wasNear = near;

            if (!pending || talking || Time.time - lastBarkTime < barkCooldown || Time.time - lastAnyBarkTime < GlobalBarkGap)
                return;

            pending = false;
            Bark();
        }

        void Bark()
        {
            bool after = HasTalked() && barksAfterTalk.Length > 0;
            string[] lines = after ? barksAfterTalk : barks;
            AudioClip[] clips = after ? barkAfterTalkClips : barkClips;
            if (lines.Length == 0)
                return;

            // Не повторять одну и ту же фразу подряд
            int index = Random.Range(0, lines.Length);
            if (lines.Length > 1 && index == lastIndex)
                index = (index + 1) % lines.Length;
            lastIndex = index;

            lastBarkTime = lastAnyBarkTime = Time.time;
            if (VillageBarks.Instance != null)
                VillageBarks.Instance.Show(displayName, lines[index], barkColor);
            if (index < clips.Length && clips[index] != null)
                voice.PlayOneShot(clips[index]);
        }

        bool HasTalked()
        {
            if (string.IsNullOrEmpty(talkedVariable) || VillageDialogue.Instance == null || VillageDialogue.Instance.runner == null)
                return false;
            var storage = VillageDialogue.Instance.runner.VariableStorage;
            return storage != null && storage.TryGetValue(talkedVariable, out bool talked) && talked;
        }
    }
}
