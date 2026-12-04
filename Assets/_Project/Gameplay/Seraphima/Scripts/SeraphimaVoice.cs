using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

namespace SG {
    // Серафима: её мысли вслух. Говорит только о том, что происходит с Эйденом и вокруг него
    // (условия — в SeraphimaCommentator и SeraphimaRelationship), и в сюжете, который начинает задания (SeraphimaStory, WorldEvent).
    // О себе и своих действиях (лечение, щит, огонь, оглушение) не говорит. Случайного шанса нет.
    //
    // Правила показа:
    //  • на экране всегда одна реплика (окно общее для сюжета и боя, см. SeraphimaDialoguePresenter);
    //  • между репликами — пауза minGap секунд;
    //  • у каждой реплики своя перезарядка, чтобы одна и та же мысль не повторялась подряд;
    //  • обычная реплика, если сейчас кто-то говорит, просто пропускается (она уже не к месту);
    //  • важная (important) — ждёт своей очереди и говорится обязательно.
    public class SeraphimaVoice : MonoBehaviour
    {
        [SerializeField] DialogueRunner barkRunner;
        [Tooltip("Пауза между репликами, с")]
        [SerializeField] float minGap = 3f;

        readonly Dictionary<string, float> readyAt = new Dictionary<string, float>();
        DialogueRunner[] otherRunners;
        float lastEnded = -100f;
        bool wasBusy;
        // Важные реплики по очереди: каждая дождётся, пока закончится предыдущая
        readonly Queue<string> queue = new Queue<string>();
        bool queueRunning;

        void Awake()
        {
            // Все остальные раннеры (сюжетные реплики): пока они идут, боевые молчат
            otherRunners = System.Array.FindAll(
                FindObjectsByType<DialogueRunner>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                r => r != barkRunner);
        }

        void Update()
        {
            // Запоминаем, когда закончилась последняя реплика (для паузы minGap)
            bool busy = Busy;
            if (wasBusy && !busy)
                lastEnded = Time.time;
            wasBusy = busy;
        }

        public bool Busy
        {
            get
            {
                if (barkRunner != null && barkRunner.IsDialogueRunning)
                    return true;
                foreach (DialogueRunner r in otherRunners)
                    if (r != null && r.IsDialogueRunning)
                        return true;
                return false;
            }
        }

        bool Free => !Busy && Time.time - lastEnded >= minGap;

        // Сказать реплику node. cooldown — через сколько секунд её можно сказать снова.
        public void Say(string node, float cooldown = 0f, bool important = false)
        {
            if (barkRunner == null || string.IsNullOrEmpty(node))
                return;
            if (readyAt.TryGetValue(node, out float t) && Time.time < t)
                return;

            if (important)
            {
                readyAt[node] = Time.time + cooldown;
                if (!queue.Contains(node))
                    queue.Enqueue(node);
                if (!queueRunning)
                    StartCoroutine(RunQueue());
                return;
            }

            if (!Free || queue.Count > 0)
                return;
            readyAt[node] = Time.time + cooldown;
            barkRunner.StartDialogue(node);
        }

        // Совместимость: WorldEvent, SeraphimaRelationship. force = важная реплика.
        public void BarkNode(string node, bool force = false) => Say(node, 0f, force);

        IEnumerator RunQueue()
        {
            queueRunning = true;
            while (queue.Count > 0)
            {
                while (!Free)
                    yield return null;
                barkRunner.StartDialogue(queue.Dequeue());
                yield return null; // раннер успевает стать занятым
            }
            queueRunning = false;
        }
    }
}
