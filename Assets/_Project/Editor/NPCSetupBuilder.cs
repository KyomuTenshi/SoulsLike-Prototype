using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Yarn.Unity;

namespace SG {
    // Tools/SoulsLike/Add NPC Gareth — ставит в открытую сцену NPC «Гарет» рядом с игроком:
    //  - модель принца с отдельным (потёртым) материалом, плащ как у игрока, анимация стойки;
    //  - тело (коллайдер, сквозь которое не пройти) и зона разговора (триггер с тегом Interactable);
    //  - задание gareth_hunt (убить врага → вернуться к Гарету), которое Гарет выдаёт в диалоге;
    //  - общий объект NPC Dialogue System с окном диалога и Yarn-проектом NPC.
    // Повторный запуск пересобирает Гарета на прежнем месте.
    public static class NPCSetupBuilder
    {
        const string Root = "Assets/_Project/Gameplay/NPC/";
        const string ProjectPath = Root + "Dialogue/NPC.yarnproject";
        const string ControllerPath = Root + "Animation/NPC_Idle.controller";
        const string PlayerControllerPath = "Assets/_Project/Gameplay/Player/Animation/Humanoid.controller";
        const string PlayerPrefabPath = "Assets/_Project/Gameplay/Player/Prefabs/Player.prefab";
        const string PrinceMaterialPath = "Assets/_Project/Art/Models/PrinceTextures/M_Prince.mat";
        const string GarethMaterialPath = "Assets/_Project/Art/Models/PrinceTextures/M_NPC_Gareth.mat";
        const string CapePath = "Assets/_Project/Art/Models/cape.fbx";
        const string FontsRoot = "Assets/_ThirdParty/Fonts/";
        const string GameArt = "Assets/_Project/Art/UI/Game/";
        const string NpcName = "NPC_Gareth";

        [MenuItem("Tools/SoulsLike/Add NPC Gareth")]
        public static void AddGareth()
        {
            PlayerManager player = Object.FindAnyObjectByType<PlayerManager>();
            if (player == null)
            {
                EditorUtility.DisplayDialog("NPC", "В открытой сцене нет игрока (PlayerManager).", "OK");
                return;
            }

            // Прежнего Гарета пересобираем на его месте
            Vector3 pos;
            Quaternion rot;
            GameObject old = GameObject.Find(NpcName);
            if (old != null)
            {
                pos = old.transform.position;
                rot = old.transform.rotation;
                Undo.DestroyObjectImmediate(old);
            }
            else
            {
                Transform p = player.transform;
                pos = Ground(p.position + p.forward * 3.5f + p.right * 1.5f, p.position.y);
                Vector3 look = p.position - pos;
                look.y = 0f;
                rot = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity;
            }

            NPCDialogueSystem system = EnsureDialogueSystem();
            if (system == null)
                return;

            GameObject npc = BuildGareth(player, pos, rot);
            Undo.RegisterCreatedObjectUndo(npc, "Add NPC Gareth");
            Selection.activeGameObject = npc;
            EditorSceneManager.MarkSceneDirty(npc.scene);
            Debug.Log($"[NPC] Гарет поставлен в {pos}. Подойдите и нажмите кнопку взаимодействия.");
        }

        // ------------------------------------------------------------ отладка в Play Mode

        [MenuItem("Tools/SoulsLike/NPC Debug/Move Player To Gareth")]
        static void DebugMovePlayer()
        {
            PlayerManager player = Object.FindAnyObjectByType<PlayerManager>();
            NPCInteractable npc = Object.FindAnyObjectByType<NPCInteractable>();
            if (player == null || npc == null) return;
            Vector3 p = npc.body.position + npc.body.forward * 1.3f;
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.SetPositionAndRotation(p, Quaternion.LookRotation(-npc.body.forward));
            if (cc != null) cc.enabled = true;
        }

        [MenuItem("Tools/SoulsLike/NPC Debug/Talk To Gareth")]
        static void DebugTalk()
        {
            PlayerManager player = Object.FindAnyObjectByType<PlayerManager>();
            NPCInteractable npc = Object.FindAnyObjectByType<NPCInteractable>();
            if (player != null && npc != null) npc.Interact(player);
        }

        [MenuItem("Tools/SoulsLike/NPC Debug/Next")]
        static void DebugNext() { Object.FindAnyObjectByType<NPCDialoguePresenter>()?.Submit(); }

        [MenuItem("Tools/SoulsLike/NPC Debug/Option Down")]
        static void DebugDown() { Object.FindAnyObjectByType<NPCDialoguePresenter>()?.Move(1); }

        [MenuItem("Tools/SoulsLike/NPC Debug/Move Player To Gareth", true)]
        [MenuItem("Tools/SoulsLike/NPC Debug/Talk To Gareth", true)]
        [MenuItem("Tools/SoulsLike/NPC Debug/Next", true)]
        [MenuItem("Tools/SoulsLike/NPC Debug/Option Down", true)]
        static bool DebugValidate() => Application.isPlaying;

        // ------------------------------------------------------------ NPC

        static GameObject BuildGareth(PlayerManager player, Vector3 pos, Quaternion rot)
        {
            GameObject npc = new GameObject(NpcName);
            npc.transform.SetPositionAndRotation(pos, rot);

            // Модель: тот же принц, что у игрока, с тем же масштабом, но другим материалом
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PrinceModelSetup.ModelPath);
            if (modelAsset != null)
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, npc.transform);
                model.name = "Model";
                CopyPlayerModelTransform(model.transform);
                Material mat = GarethMaterial();
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        mats[i] = mat;
                    r.sharedMaterials = mats;
                }

                Animator anim = model.GetComponent<Animator>();
                if (anim == null) anim = model.AddComponent<Animator>();
                anim.runtimeAnimatorController = IdleController();
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            }
            else
            {
                Debug.LogError("[NPC] Не найдена модель " + PrinceModelSetup.ModelPath);
            }

            AddCape(player, npc.transform);

            // Тело: сквозь Гарета не пройти, камера и удары оружия его не задевают
            CapsuleCollider body = npc.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 0.9f, 0f);
            body.height = 1.8f;
            body.radius = 0.32f;
            npc.layer = BodyLayer();

            // Зона разговора
            GameObject zone = new GameObject("Talk Zone");
            zone.transform.SetParent(npc.transform, false);
            zone.layer = 2; // Ignore Raycast: камера и лучи её не видят, а поиск взаимодействий видит
            zone.tag = "Interactable";
            SphereCollider sphere = zone.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.center = new Vector3(0f, 1f, 0f);
            sphere.radius = 1.6f;
            NPCInteractable talk = zone.AddComponent<NPCInteractable>();
            talk.interactableText = "Говорить";
            talk.npcName = "Гарет";
            talk.startNode = "Gareth_Start";
            talk.body = npc.transform;
            talk.radius = 1.6f;

            AddQuest(npc, player);
            return npc;
        }

        static void AddQuest(GameObject npc, PlayerManager player)
        {
            Quest q = npc.AddComponent<Quest>();
            q.id = "gareth_hunt";
            q.title = "Покой оруженосца";
            q.description = "Старый рыцарь Гарет просит освободить своего бывшего оруженосца, которого поглотило проклятие.";
            q.mainQuest = false;
            q.startOnBegin = false;

            Transform enemy = FindEnemy(npc.transform.position, player);
            q.objectives = new List<QuestObjective>
            {
                new QuestObjective { id = "kill", text = "Освободить одержимого оруженосца", type = ObjectiveType.KillTargets, target = enemy },
                new QuestObjective { id = "return", text = "Вернуться к Гарету", type = ObjectiveType.ReachLocation, target = npc.transform, reachRadius = 3f },
            };
            if (enemy == null)
                Debug.LogWarning("[NPC] В сцене не нашёлся враг для задания — укажите цель первой задачи Гарета вручную.");
        }

        static Transform FindEnemy(Vector3 near, PlayerManager player)
        {
            GameObject named = GameObject.Find("Humanoid Enemy");
            if (named != null)
                return named.transform;

            Transform best = null;
            float bestDist = float.MaxValue;
            foreach (CharacterStatsManager s in Object.FindObjectsByType<CharacterStatsManager>(FindObjectsSortMode.None))
            {
                if (s is PlayerStatsManager || s.transform.IsChildOf(player.transform))
                    continue;
                string n = s.gameObject.name.ToLowerInvariant();
                if (n.Contains("companion") || n.Contains("seraphim"))
                    continue;
                float d = (s.transform.position - near).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = s.transform; }
            }
            return best;
        }

        static void CopyPlayerModelTransform(Transform model)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (prefab == null) return;
            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Prince") continue;
                model.localPosition = t.localPosition;
                model.localRotation = t.localRotation;
                model.localScale = t.localScale;
                return;
            }
        }

        // Плащ — в той же посадке, что у игрока в сцене (если он там есть)
        static void AddCape(PlayerManager player, Transform npc)
        {
            GameObject capeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CapePath);
            if (capeAsset == null) return;

            Transform playerCape = null;
            foreach (Transform t in player.GetComponentsInChildren<Transform>(true))
                if (t.name.ToLowerInvariant().StartsWith("cape")) { playerCape = t; break; }

            GameObject cape = (GameObject)PrefabUtility.InstantiatePrefab(capeAsset, npc);
            cape.name = "Cape";
            if (playerCape != null)
            {
                Matrix4x4 rel = player.transform.worldToLocalMatrix * playerCape.localToWorldMatrix;
                cape.transform.localPosition = rel.GetColumn(3);
                cape.transform.localRotation = Quaternion.Inverse(player.transform.rotation) * playerCape.rotation;
                Vector3 ls = playerCape.lossyScale;
                Vector3 ps = player.transform.lossyScale;
                cape.transform.localScale = new Vector3(ls.x / ps.x, ls.y / ps.y, ls.z / ps.z);
                Renderer src = playerCape.GetComponentInChildren<Renderer>();
                Renderer dst = cape.GetComponentInChildren<Renderer>();
                if (src != null && dst != null)
                    dst.sharedMaterials = src.sharedMaterials;
            }
            else
            {
                cape.transform.localPosition = new Vector3(0f, 1.5f, -0.12f);
                cape.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                cape.transform.localScale = Vector3.one * 100f;
            }
            foreach (Collider c in cape.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
        }

        static int BodyLayer()
        {
            // Слой, о который упирается контроллер игрока (8), но который игнорируют камера (8, 9, 10) и оружие
            foreach (int l in new[] { 9, 10 })
                if (!Physics.GetIgnoreLayerCollision(8, l))
                    return l;
            return 3;
        }

        static Vector3 Ground(Vector3 p, float fallbackY)
        {
            int mask = (1 << 0) | (1 << 3);
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f, mask, QueryTriggerInteraction.Ignore))
                return hit.point;
            p.y = fallbackY;
            return p;
        }

        static Material GarethMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(GarethMaterialPath);
            if (mat != null) return mat;
            Material src = AssetDatabase.LoadAssetAtPath<Material>(PrinceMaterialPath);
            mat = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            // Потемневшая, потёртая броня старого рыцаря
            mat.SetColor("_BaseColor", new Color(0.6f, 0.57f, 0.52f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.55f);
            AssetDatabase.CreateAsset(mat, GarethMaterialPath);
            return mat;
        }

        // Контроллер с одной стойкой: клип покоя из локомоции игрока
        static RuntimeAnimatorController IdleController()
        {
            AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null) return existing;

            Motion idle = null;
            AnimatorController playerCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
            if (playerCtrl != null)
                foreach (ChildAnimatorState s in playerCtrl.layers[0].stateMachine.states)
                    if (s.state.name == "Locomotion" && s.state.motion is BlendTree tree)
                        foreach (ChildMotion c in tree.children)
                            if (c.position == Vector2.zero) { idle = c.motion; break; }

            System.IO.Directory.CreateDirectory(Root + "Animation");
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorState st = ctrl.layers[0].stateMachine.AddState("Idle");
            st.motion = idle;
            ctrl.layers[0].stateMachine.defaultState = st;
            if (idle == null)
                Debug.LogWarning("[NPC] Не найден клип покоя — Гарет будет стоять в T-позе.");
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        // ------------------------------------------------------------ dialogue system

        static NPCDialogueSystem EnsureDialogueSystem()
        {
            YarnProject project = AssetDatabase.LoadAssetAtPath<YarnProject>(ProjectPath);
            if (project == null)
            {
                EditorUtility.DisplayDialog("NPC", "Не найден Yarn-проект " + ProjectPath + ". Обновите ассеты (Assets → Refresh).", "OK");
                return null;
            }

            NPCDialogueSystem system = Object.FindAnyObjectByType<NPCDialogueSystem>(FindObjectsInactive.Include);
            if (system != null)
                Undo.DestroyObjectImmediate(system.gameObject);

            GameObject go = new GameObject("NPC Dialogue System");
            Undo.RegisterCreatedObjectUndo(go, "NPC Dialogue System");
            system = go.AddComponent<NPCDialogueSystem>();

            GameObject runnerGo = new GameObject("NPC Dialogue Runner");
            runnerGo.transform.SetParent(go.transform, false);
            NPCDialoguePresenter presenter = runnerGo.AddComponent<NPCDialoguePresenter>();
            presenter.nameFont = AssetDatabase.LoadAssetAtPath<Font>(FontsRoot + "EBGaramond/EBGaramond-Bold.ttf");
            presenter.textFont = AssetDatabase.LoadAssetAtPath<Font>(FontsRoot + "EBGaramond/EBGaramond-SemiBold.ttf");
            presenter.nameTagSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GameArt + "HUD_Name_Tag.png");
            presenter.nameLineSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GameArt + "HUD_Name_Line.png");

            InMemoryVariableStorage storage = runnerGo.AddComponent<InMemoryVariableStorage>();
            DialogueRunner runner = runnerGo.AddComponent<DialogueRunner>();
            var so = new SerializedObject(runner);
            SerializedProperty prop = so.FindProperty("yarnProject");
            if (prop != null) prop.objectReferenceValue = project;
            prop = so.FindProperty("autoStart");
            if (prop != null) prop.boolValue = false;
            prop = so.FindProperty("variableStorage");
            if (prop != null) prop.objectReferenceValue = storage;
            so.ApplyModifiedPropertiesWithoutUndo();
            runner.DialoguePresenters = new DialoguePresenterBase[] { presenter };

            system.runner = runner;
            EditorUtility.SetDirty(runner);
            EditorUtility.SetDirty(system);
            return system;
        }
    }
}
