using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

namespace SG {
    // Пыточная Dungeon Master'а. Команды для Dungeon.yarn:
    //   <<pull_lever>>  — рычаг опускается, цепи раскачиваются и звенят
    //   <<give_torch>>  — Эйден берёт факел в левую руку (щит убирается)
    //   <<open_way>>    — решётка выхода из зала поднимается
    // Выход в деревню (в конце коридора, у лестницы наверх) — LevelPortal. При возвращении в пыточную
    // переменные Yarn восстанавливает LevelTravel, а здесь по ним возвращается обстановка: рычаг, решётка, факел.
    public class DungeonScene : MonoBehaviour
    {
        public DialogueRunner runner;
        public Transform lever;
        public Transform exitGate;
        public float exitGateRise = 3.6f;
        public List<Transform> chains = new List<Transform>();
        public AudioClip chainsSound;
        public Material torchFireMaterial;

        bool leverPulled, gateOpen;
        float chainSwing;
        Transform player;

        void Awake()
        {
            if (runner != null)
            {
                runner.AddCommandHandler("pull_lever", PullLever);
                runner.AddCommandHandler("give_torch", GiveTorch);
                runner.AddCommandHandler("open_way", OpenWay);
            }
        }

        // Переменные Yarn уже восстановлены (sceneLoaded идёт до Start)
        void Start()
        {
            FindPlayer();
            if (runner == null)
                return;
            var storage = runner.VariableStorage;
            if (storage.TryGetValue("$dm_lever", out bool lever) && lever && this.lever != null)
            {
                leverPulled = true;
                this.lever.localRotation = Quaternion.Euler(70f, 0f, 0f);
            }
            if (storage.TryGetValue("$dm_done", out bool done) && done)
            {
                if (exitGate != null && !gateOpen)
                {
                    gateOpen = true;
                    exitGate.localPosition += Vector3.up * exitGateRise;
                }
                if (!(storage.TryGetValue("$dm_torch_refused", out bool refused) && refused))
                    GiveTorch();
            }
        }

        void FindPlayer()
        {
            if (player != null)
                return;
            PlayerManager pm = FindFirstObjectByType<PlayerManager>();
            if (pm != null)
                player = pm.transform;
        }

        void Update()
        {
            FindPlayer();

            // Цепи качаются и затухают
            chainSwing = Mathf.MoveTowards(chainSwing, 0f, Time.deltaTime * 0.25f);
            for (int i = 0; i < chains.Count; i++)
                if (chains[i] != null)
                    chains[i].localRotation = Quaternion.Euler(
                        Mathf.Sin(Time.time * 3.1f + i) * 14f * chainSwing, 0f, Mathf.Cos(Time.time * 2.7f + i * 1.7f) * 10f * chainSwing);        }

        void PullLever()
        {
            if (leverPulled)
                return;
            leverPulled = true;
            chainSwing = 1f;
            if (lever != null)
                StartCoroutine(Rotate(lever, Quaternion.Euler(70f, 0f, 0f), 0.35f));
            if (chainsSound != null)
                AudioSource.PlayClipAtPoint(chainsSound, lever != null ? lever.position : transform.position);
        }

        void OpenWay()
        {
            if (gateOpen || exitGate == null)
                return;
            gateOpen = true;
            chainSwing = Mathf.Max(chainSwing, 0.4f);
            StartCoroutine(Move(exitGate, exitGate.localPosition + Vector3.up * exitGateRise, 2.5f));
        }

        void GiveTorch()
        {
            FindPlayer();
            if (player == null)
                return;
            Animator animator = player.GetComponentInChildren<Animator>();
            Transform hand = animator != null ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            if (hand == null || hand.Find("Torch") != null)
                return;

            // Щит убираем: в левой руке теперь факел
            foreach (WeaponHolderSlot slot in player.GetComponentsInChildren<WeaponHolderSlot>())
                if (slot.isLeftHandSlot && slot.currentWeaponModel != null)
                    slot.currentWeaponModel.SetActive(false);

            GameObject torch = new GameObject("Torch");
            torch.transform.SetParent(hand, false);
            torch.transform.localPosition = new Vector3(0f, 0.08f, 0.02f);
            torch.transform.localRotation = Quaternion.identity;

            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Handle";
            Destroy(handle.GetComponent<Collider>());
            handle.transform.SetParent(torch.transform, false);
            handle.transform.localScale = new Vector3(0.05f, 0.3f, 0.05f);
            handle.GetComponent<Renderer>().material.color = new Color(0.3f, 0.2f, 0.12f);

            // Пламя смотрит вверх в мире, как бы ни поворачивалась кисть
            GameObject flame = new GameObject("Flame");
            flame.transform.SetParent(torch.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0.32f, 0f);
            flame.AddComponent<KeepUpright>();
            ParticleSystem ps = flame.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.18f, 0.9f), new Color(1f, 0.8f, 0.35f, 0.9f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 35f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.05f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
            if (torchFireMaterial != null)
                flame.GetComponent<ParticleSystemRenderer>().sharedMaterial = torchFireMaterial;

            Light light = flame.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.3f);
            light.range = 9f;
            light.intensity = 2.2f;
            flame.AddComponent<FlickerLight>();
        }

        static IEnumerator Rotate(Transform target, Quaternion to, float time)
        {
            Quaternion from = target.localRotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / time)
            {
                target.localRotation = Quaternion.Slerp(from, to, t);
                yield return null;
            }
            target.localRotation = to;
        }

        static IEnumerator Move(Transform target, Vector3 to, float time)
        {
            Vector3 from = target.localPosition;
            for (float t = 0f; t < 1f; t += Time.deltaTime / time)
            {
                target.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            target.localPosition = to;
        }
    }
}
