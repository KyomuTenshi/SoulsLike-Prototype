using System.IO;
using System.Linq;
using UnityEditor;
using Unity.AI.Navigation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace SG
{
    // Перенос из Souls-Like-Prototype. Humanoid.controller, Camera Holder.prefab, оружие, данные предметов и атак врага
    // скопированы из оригинала (с теми же GUID), здесь собираются игрок, манекен, враг и тестовая сцена.
    //   Tools ▸ SoulsLike ▸ Build Player Prefab — пересоздаёт Player.prefab, Training Dummy.prefab и Enemy.prefab
    //   Tools ▸ SoulsLike ▸ Build Test Location — пересоздаёт сцену TestLocation
    public static partial class PlayerSetupBuilder
    {
        const string MannequinPath = "Assets/_ThirdParty/Animation/Universal Animation Library 2[Source]/Female Mannequin/Unity/Mannequin_F.fbx";

        const string ControllerPath = "Assets/_Project/Gameplay/Player/Animation/Humanoid.controller";
        const string PlayerPrefabPath = "Assets/_Project/Gameplay/Player/Prefabs/Player.prefab";
        const string CameraPrefabPath = "Assets/_Project/Gameplay/Player/Prefabs/Camera Holder.prefab";
        const string DummyPrefabPath = "Assets/_Project/Gameplay/Testing/Prefabs/Training Dummy.prefab";
        const string EnemyPrefabPath = "Assets/_Project/Gameplay/Enemies/Prefabs/Enemy.prefab";
        const string NavMeshPath = "Assets/_Project/Scenes/Test/TestLocation/NavMesh-TestLocation.asset";
        const string MaterialsFolder = "Assets/_Project/Art/Materials";
        const string ScenePath = "Assets/_Project/Scenes/Test/TestLocation.unity";

        // Данные из оригинала (Assets/_Project/Prefabs/Player.prefab)
        const string SwordPath = "Assets/_Project/Data/Items/Weapons/Sword.asset";
        const string ShieldPath = "Assets/_Project/Data/Items/Weapons/Shield.asset";
        const string UnarmedPath = "Assets/_Project/Data/Items/Unarmed.asset";
        const string SwordPickUpPath = "Assets/_Project/Gameplay/Items/Prefabs/Sword.prefab";
        const string ButcherSwordPath = "Assets/_Project/Data/Items/Weapons/Butcher Sword.asset";
        const string EnemyActionsFolder = "Assets/_Project/Gameplay/Enemies/Actions";
        const string BloodSplatterPath = "Assets/_Project/Data/Prefabs/VFX/Blood Splatter.prefab";
        const string SoundsFolder = "Assets/_ThirdParty/Free Fantasy SFX Pack By TomMusic/WAV Files/SFX/Attacks/Sword Attacks Hits and Blocks";

        // Смещение точки крепления оружия в левой руке (Left Hand Override в оригинале)
        static readonly Vector3 LeftHandOverridePosition = new Vector3(-0.025f, 0.02f, 0.005f);
        static readonly Quaternion LeftHandOverrideRotation = new Quaternion(-0.0004758875f, 0.021809703f, -0.02180961f, 0.9995242f);

        // Слои как в Souls-Like-Prototype
        const int EnvironmentLayer = 3;
        const int ControllerLayer = 8;
        const int CharacterLayer = 9;
        const int CharacterColliderBlockerLayer = 10;

        [MenuItem("Tools/SoulsLike/Build Player Prefab")]
        static void BuildPlayer()
        {
            SetupLayers();
            BuildPlayerPrefab();
            BuildDummyPrefab();
            BuildEnemyPrefab();
            BuildHumanoidPrefab();
            BuildCompanionPrefab();
            BuildBossPrefab();
            Debug.Log("[PlayerSetupBuilder] Player, Training Dummy, Enemy, Humanoid Enemy, Companion и Boss собраны.");
        }

        [MenuItem("Tools/SoulsLike/Build Test Location")]
        static void BuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            SetupLayers();

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
                playerPrefab = BuildPlayerPrefab();

            GameObject dummyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DummyPrefabPath);
            if (dummyPrefab == null)
                dummyPrefab = BuildDummyPrefab();

            GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
            if (enemyPrefab == null)
                enemyPrefab = BuildEnemyPrefab();

            GameObject cameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CameraPrefabPath);
            if (cameraPrefab == null)
            {
                Debug.LogError($"[PlayerSetupBuilder] Не найден {CameraPrefabPath}");
                return;
            }

            BuildTestScene(playerPrefab, dummyPrefab, enemyPrefab, cameraPrefab);
            Debug.Log("[PlayerSetupBuilder] Сцена TestLocation собрана.");
        }

        #region Layers
        static void SetupLayers()
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");

            SetLayer(layers, EnvironmentLayer, "Environment");
            SetLayer(layers, ControllerLayer, "Controller");
            SetLayer(layers, CharacterLayer, "Character");
            SetLayer(layers, CharacterColliderBlockerLayer, "Character Collider Blocker");

            // Тег предметов, которые можно подобрать (CheckForInteractableObject)
            SerializedProperty tags = tagManager.FindProperty("tags");
            bool hasInteractableTag = false;
            for (int i = 0; i < tags.arraySize; i++)
                hasInteractableTag |= tags.GetArrayElementAtIndex(i).stringValue == "Interactable";

            if (!hasInteractableTag)
            {
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Interactable";
            }

            tagManager.ApplyModifiedProperties();

            // Слои Damageable Character / Damage Collider и матрица столкновений хитбоксов
            LimbHitboxBuilder.SetupLayersAndMatrix();
        }

        static void SetLayer(SerializedProperty layers, int index, string layerName)
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(index);

            if (string.IsNullOrEmpty(layer.stringValue))
                layer.stringValue = layerName;
            else if (layer.stringValue != layerName)
                Debug.LogWarning($"[PlayerSetupBuilder] Слой {index} уже занят: \"{layer.stringValue}\" (ожидался \"{layerName}\").");
        }
        #endregion

        #region Player
        // Значения компонентов — из Assets/_Project/Prefabs/Player.prefab оригинала
        static GameObject BuildPlayerPrefab()
        {
            RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            if (controller == null)
            {
                Debug.LogError($"[PlayerSetupBuilder] Не найден {ControllerPath}");
                return null;
            }

            WeaponItem sword = AssetDatabase.LoadAssetAtPath<WeaponItem>(SwordPath);
            WeaponItem shield = AssetDatabase.LoadAssetAtPath<WeaponItem>(ShieldPath);
            AssignWhooshes(sword);
            AssignWhooshes(AssetDatabase.LoadAssetAtPath<WeaponItem>(ButcherSwordPath));
            WeaponItem unarmed = AssetDatabase.LoadAssetAtPath<WeaponItem>(UnarmedPath);

            GameObject root = new GameObject("Player");
            root.layer = CharacterLayer;

            AddCharacterController(root);

            // Kinematic Rigidbody: без него оружие (триггер) не засчитывало бы касание хитбоксов (тоже триггеров)
            AddKinematicRigidbody(root);

            InputHandler inputHandler = root.AddComponent<InputHandler>();
            PlayerLocomotionManager locomotion = root.AddComponent<PlayerLocomotionManager>();
            root.AddComponent<PlayerManager>();
            PlayerInventoryManager inventory = root.AddComponent<PlayerInventoryManager>();
            root.AddComponent<PlayerCombatManager>();
            root.AddComponent<PlayerStatsManager>();
            PlayerEffectsManager effects = root.AddComponent<PlayerEffectsManager>();
            CharacterSoundFXManager soundFX = root.AddComponent<CharacterSoundFXManager>();
            AddFootsteps(root);

            SetValues(inputHandler,
                ("rollTapTime", 0.2f),
                ("gamepadCameraSpeed", 220f));

            SetValues(locomotion,
                ("movementSpeed", 6f),
                ("walkingSpeed", 2f),
                ("sprintSpeed", 9.5f),
                ("rotationSpeed", 20f),
                ("rollDistance", 4.5f),
                ("rollDuration", 0.6f),
                ("rollSlowDown", 0.5f),
                ("backstepDistance", 2.2f),
                ("backstepDuration", 0.42f),
                ("backstepSlowDown", 0.5f),
                ("hardLandingFallTime", 0.5f),
                ("softLandingRecoveryTime", 0.15f),
                ("jumpDistance", 4f),
                ("jumpHeight", 1.8f),
                ("sprintStopDistance", 0.8f),
                ("sprintStopDuration", 0.25f),
                ("minSprintTimeForStop", 0.4f),
                ("sprintReleaseGrace", 0.15f));

            inventory.weaponsInRightHandSlots = new WeaponItem[] { sword, null };
            inventory.weaponsInLeftHandSlots = new WeaponItem[] { shield, null };

            effects.bloodSplatterFX = LoadBloodSplatter();
            soundFX.takingDamageSounds = LoadDamageSounds();
            soundFX.blockingSounds = LoadBlockSounds();

            // Расходники (X — использовать, ↓ — следующий) и чип в первом слоте
            EnsureShieldCanBlock(shield);
            inventory.consumableInventory = new System.Collections.Generic.List<ConsumableItem>
            {
                FindAsset<ConsumableItem>("Estus Flask"),
                FindAsset<ConsumableItem>("Fire Bomb"),
            }.Where(item => item != null).ToList();
            inventory.ringSlot01 = FindAsset<RingItem>("Ring of Strength");

            GameObject model = AddModel(root, controller);
            model.AddComponent<PlayerAnimatorManager>();

            PlayerWeaponSlotManager weaponSlotManager = model.AddComponent<PlayerWeaponSlotManager>();
            weaponSlotManager.unarmedWeapon = unarmed;
            AddWeaponHolderSlots(model);

            // Точка захвата цели (EP: lock-on) — на уровне груди
            root.GetComponent<PlayerManager>().lockOnTransform = AddLockOnTransform(root);

            SavePrefab(root, PlayerPrefabPath);

            // Модель игрока — prince mixamo (PrinceModelSetup): та же сборка, затем замена модели и хитбоксов
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrinceModelSetup.ModelPath) != null)
            {
                PrinceModelSetup.ApplyToPrefab(PlayerPrefabPath);
                LimbHitboxBuilder.BuildHitboxes(PlayerPrefabPath);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        }

        // Слоты оружия на костях кистей, как в оригинале: правое оружие крепится к кисти,
        // левое — к дочерней точке Left Hand Override
        static void AddWeaponHolderSlots(GameObject model)
        {
            Animator animator = model.GetComponent<Animator>();
            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);

            if (rightHand == null || leftHand == null)
            {
                Debug.LogError("[PlayerSetupBuilder] У модели не найдены кости кистей");
                return;
            }

            WeaponHolderSlot rightSlot = rightHand.gameObject.AddComponent<WeaponHolderSlot>();
            rightSlot.isRightHandSlot = true;

            GameObject leftOverride = new GameObject("Left Hand Override");
            leftOverride.layer = ControllerLayer;
            leftOverride.transform.SetParent(leftHand, false);
            leftOverride.transform.localPosition = LeftHandOverridePosition;
            leftOverride.transform.localRotation = LeftHandOverrideRotation;

            WeaponHolderSlot leftSlot = leftHand.gameObject.AddComponent<WeaponHolderSlot>();
            leftSlot.isLeftHandSlot = true;
            leftSlot.parentOverride = leftOverride.transform;
        }
        #endregion

        #region Training Dummy
        // Нет в оригинале: манекен без ИИ для проверки ударов (враги придут на этапе 13)
        static GameObject BuildDummyPrefab()
        {
            RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);

            GameObject root = new GameObject("Training Dummy");
            root.layer = CharacterLayer;

            // Обычная капсула: игрок упирается в манекен и не проходит сквозь него
            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0, 0.9f, 0);
            capsule.height = 1.8f;
            capsule.radius = 0.3f;

            root.AddComponent<TrainingDummyManager>();
            TrainingDummyStatsManager stats = root.AddComponent<TrainingDummyStatsManager>();
            stats.teamIDNumber = 1;
            CharacterEffectsManager effects = root.AddComponent<CharacterEffectsManager>();
            CharacterSoundFXManager soundFX = root.AddComponent<CharacterSoundFXManager>();
            AddFootsteps(root);

            effects.bloodSplatterFX = LoadBloodSplatter();
            soundFX.takingDamageSounds = LoadDamageSounds();

            GameObject model = AddModel(root, controller);
            model.AddComponent<CharacterAnimatorManager>();

            // Манекен тоже можно захватить (lock-on)
            root.GetComponent<TrainingDummyManager>().lockOnTransform = AddLockOnTransform(root);

            return SavePrefab(root, DummyPrefabPath);
        }
        #endregion

        #region Enemy
        // Значения компонентов — из Assets/_Project/Gameplay/Enemies/Prefabs/Enemy.prefab оригинала.
        // Удар в спину и рипост (Back Stab / Riposte Collider), одежда (Peasant)
        // и блокер персонажа (Character Collider Blocker, этап 14) придут вместе со своими механиками.
        static GameObject BuildEnemyPrefab()
        {
            RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            WeaponItem butcherSword = AssetDatabase.LoadAssetAtPath<WeaponItem>(ButcherSwordPath);
            WeaponItem unarmed = AssetDatabase.LoadAssetAtPath<WeaponItem>(UnarmedPath);
            EnemyAttackAction attack01 = AssetDatabase.LoadAssetAtPath<EnemyAttackAction>($"{EnemyActionsFolder}/Attack 01.asset");
            EnemyAttackAction attack02 = AssetDatabase.LoadAssetAtPath<EnemyAttackAction>($"{EnemyActionsFolder}/Attack 02.asset");

            GameObject root = new GameObject("Enemy");
            root.layer = CharacterLayer;

            AddCharacterController(root);
            AddKinematicRigidbody(root);

            EnemyStatsManager stats = root.AddComponent<EnemyStatsManager>();
            EnemyManager enemy = root.AddComponent<EnemyManager>();
            EnemyEffectsManager effects = root.AddComponent<EnemyEffectsManager>();
            EnemyLocomotionManager locomotion = root.AddComponent<EnemyLocomotionManager>();
            EnemyInventoryManager inventory = root.AddComponent<EnemyInventoryManager>();
            CharacterSoundFXManager soundFX = root.AddComponent<CharacterSoundFXManager>();
            AddFootsteps(root);

            stats.teamIDNumber = 1;
            stats.healthLevel = 10;

            enemy.movementSpeed = 5;
            enemy.rotationSpeed = 15;
            enemy.maximumAggroRadius = 4;
            enemy.detectionRadius = 20;
            enemy.minimumDetectionAngle = -50;
            enemy.maximumDetectionAngle = 50;
            enemy.allowAIToPerformCombos = true;
            enemy.comboLikelyHood = 50;

            // Слой Character (9): игрок
            LayerMask characterMask = 1 << CharacterLayer;
            locomotion.detectionLayer = characterMask;

            inventory.rightWeapon = butcherSword;

            effects.bloodSplatterFX = LoadBloodSplatter();
            soundFX.takingDamageSounds = LoadDamageSounds();

            enemy.lockOnTransform = AddLockOnTransform(root, 1.35f);

            // NavMeshAgent — на дочернем объекте: путь считает он, а двигает врага CharacterController
            GameObject agentObject = new GameObject("NavmeshAgent");
            agentObject.layer = CharacterLayer;
            agentObject.transform.SetParent(root.transform, false);
            NavMeshAgent agent = agentObject.AddComponent<NavMeshAgent>();
            agent.radius = 0.5f;
            agent.height = 2f;
            agent.speed = 3.5f;
            agent.acceleration = 8f;
            agent.angularSpeed = 120f;
            agent.stoppingDistance = 0.5f;

            // Состояния ИИ (в оригинале — дочерний объект Enemy States). Начальное — засада: враг сидит,
            // пока игрок не подойдёт ближе 2 м, потом встаёт и гонится.
            GameObject statesObject = new GameObject("Enemy States");
            statesObject.transform.SetParent(root.transform, false);
            AmbushState ambush = AddState<AmbushState>(statesObject, "Ambush State");
            AttackState attack = AddState<AttackState>(statesObject, "Attack State");
            CombatStanceState combatStance = AddState<CombatStanceState>(statesObject, "Combat Stance State");
            PursueTargetState pursue = AddState<PursueTargetState>(statesObject, "Pursue Target State");
            IdleState idle = AddState<IdleState>(statesObject, "Idle State");
            RotateTowardsTargetState rotate = AddState<RotateTowardsTargetState>(statesObject, "Rotate Towards Target State");

            ambush.isSleeping = true;
            ambush.detectionRadius = 2;
            ambush.detectionLayer = characterMask;
            ambush.pursueTargetState = pursue;

            attack.rotateTowardsTargetState = rotate;
            attack.combatStanceState = combatStance;
            attack.pursueTargetState = pursue;

            combatStance.attackState = attack;
            combatStance.pursueTargetState = pursue;
            combatStance.enemyAttacks = new[] { attack01, attack02 }.Where(a => a != null).ToArray();
            combatStance.circlingDistance = 2.5f;
            combatStance.circlingDistanceTolerance = 0.4f;

            pursue.combatStanceState = combatStance;
            pursue.rotateTowardsTargetState = rotate;
            pursue.loseTargetDistance = 10;

            idle.pursueTargetState = pursue;
            idle.detectionLayer = characterMask;

            rotate.combatStanceState = combatStance;

            enemy.currentState = ambush;

            GameObject model = AddModel(root, controller);
            model.AddComponent<EnemyAnimatorManager>();
            EnemyWeaponSlotManager weaponSlotManager = model.AddComponent<EnemyWeaponSlotManager>();
            weaponSlotManager.unarmedWeapon = unarmed;

            // В оригинале у врага только слот правой руки
            Transform rightHand = model.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            if (rightHand != null)
                rightHand.gameObject.AddComponent<WeaponHolderSlot>().isRightHandSlot = true;

            // Полоска здоровья над головой — в стиле HUD
            stats.enemyHealthBar = HUDBuilder.BuildEnemyHealthBar(root.transform, 2.15f);

            return SavePrefab(root, EnemyPrefabPath);
        }

        static T AddState<T>(GameObject parent, string name) where T : State
        {
            GameObject stateObject = new GameObject(name);
            stateObject.transform.SetParent(parent.transform, false);
            return stateObject.AddComponent<T>();
        }
        #endregion

        #region Character Helpers
        static void AddCharacterController(GameObject root)
        {
            CharacterController characterController = root.AddComponent<CharacterController>();
            characterController.center = new Vector3(0, 0.9f, 0);
            characterController.height = 1.8f;
            characterController.radius = 0.3f;
            characterController.slopeLimit = 45;
            characterController.stepOffset = 0.3f;
            characterController.skinWidth = 0.02f;
            characterController.minMoveDistance = 0;
        }

        static void AddKinematicRigidbody(GameObject root)
        {
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.None;
        }

        static Transform AddLockOnTransform(GameObject root, float height = 1.35f)
        {
            GameObject lockOn = new GameObject("Lock On Transform");
            lockOn.layer = root.layer;
            lockOn.transform.SetParent(root.transform, false);
            lockOn.transform.localPosition = new Vector3(0f, height, 0f);
            return lockOn.transform;
        }

        static GameObject AddModel(GameObject root, RuntimeAnimatorController controller)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MannequinPath);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            SetLayerRecursively(model, ControllerLayer);

            Animator animator = model.GetComponent<Animator>();
            if (animator == null)
                animator = model.AddComponent<Animator>();

            animator.runtimeAnimatorController = controller;
            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(MannequinPath).OfType<Avatar>().FirstOrDefault();
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            return model;
        }

        static GameObject SavePrefab(GameObject root, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            // Хитбоксы конечностей (EP116) — по костям уже сохранённого префаба
            LimbHitboxBuilder.BuildHitboxes(path);

            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static GameObject LoadBloodSplatter()
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(BloodSplatterPath);
        }

        const string ProjectSfx = "Assets/_Project/Audio/SFX/";
        const string MusicFolder = "Assets/_ThirdParty/Music/Game Piano Music/ogg/";

        // Шаги по снегу (Audio/SFX/Footstep_Snow_0N)
        static void AddFootsteps(GameObject root, float pitch = 1f)
        {
            FootstepSounds steps = root.AddComponent<FootstepSounds>();
            steps.footsteps = new[] { 1, 2, 3, 4 }
                .Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"{ProjectSfx}Footstep_Snow_0{i}.wav"))
                .Where(clip => clip != null)
                .ToArray();
            steps.pitch = pitch;
        }

        // Взмахи меча (Sword Attack 1–3) — у оружия, проигрывает PlayerWeaponSlotManager
        static void AssignWhooshes(WeaponItem weapon)
        {
            if (weapon == null)
                return;

            weapon.weaponWhooshes = new[] { 1, 2, 3 }
                .Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundsFolder}/Sword Attack {i}.wav"))
                .Where(clip => clip != null)
                .ToArray();
            EditorUtility.SetDirty(weapon);
        }

        // Музыка локации: спокойная тема и тема босса
        static void CreateWorldMusic()
        {
            WorldMusic music = new GameObject("World Music").AddComponent<WorldMusic>();
            music.explorationMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicFolder + "Piano 1.ogg");
            music.bossMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicFolder + "Piano 7.ogg");
        }

        static AudioClip[] LoadDamageSounds()
        {
            return new[] { 1, 2, 3 }
                .Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundsFolder}/Sword Impact Hit {i}.wav"))
                .Where(clip => clip != null)
                .ToArray();
        }

        static void SetValues(Object target, params (string name, float value)[] values)
        {
            SerializedObject serialized = new SerializedObject(target);

            foreach (var (name, value) in values)
            {
                SerializedProperty property = serialized.FindProperty(name);

                if (property == null)
                    Debug.LogWarning($"[PlayerSetupBuilder] Поле {name} не найдено в {target.GetType().Name}");
                else
                    property.floatValue = value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        #endregion

        #region Scene
        static void BuildTestScene(GameObject playerPrefab, GameObject dummyPrefab, GameObject enemyPrefab, GameObject cameraPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Камеру по умолчанию заменяет камера из Camera Holder
            GameObject defaultCamera = GameObject.Find("Main Camera");
            if (defaultCamera != null)
                Object.DestroyImmediate(defaultCamera);

            Material floor = GetOrCreateMaterial("M_Floor", new Color(0.45f, 0.45f, 0.45f));
            Material wall = GetOrCreateMaterial("M_Wall", new Color(0.62f, 0.58f, 0.52f));
            Material trap = GetOrCreateMaterial("M_Damage_Trap", new Color(0.7f, 0.15f, 0.12f));

            GameObject environment = new GameObject("Environment");

            // Пол: верх на высоте 0
            CreateBlock(environment.transform, "Floor", new Vector3(0, -0.5f, 0), new Vector3(60, 1, 60), Quaternion.identity, floor);

            // Стены и колонны — проверить, как камера упирается в препятствия
            CreateBlock(environment.transform, "Wall North", new Vector3(0, 2, 12), new Vector3(20, 4, 1), Quaternion.identity, wall);
            CreateBlock(environment.transform, "Wall East", new Vector3(10, 2, 4), new Vector3(1, 4, 16), Quaternion.identity, wall);
            CreateBlock(environment.transform, "Pillar 1", new Vector3(-4, 1.5f, 5), new Vector3(1, 3, 1), Quaternion.identity, wall);
            CreateBlock(environment.transform, "Pillar 2", new Vector3(-7, 1.5f, 2), new Vector3(1, 3, 1), Quaternion.identity, wall);
            CreateBlock(environment.transform, "Pillar 3", new Vector3(-4, 1.5f, -1), new Vector3(1, 3, 1), Quaternion.identity, wall);

            // Ступеньки (по 0.25 м — в пределах Step Offset)
            for (int i = 0; i < 4; i++)
            {
                float height = (i + 1) * 0.25f;
                CreateBlock(environment.transform, $"Step {i + 1}", new Vector3(4, height / 2, -4 - i), new Vector3(3, height, 1), Quaternion.identity, wall);
            }

            // Падение и приземление: пандус 19° на платформу 1.5 м (мягкое приземление),
            // дальше длинный пандус на платформу 8 м (падение дольше 0.5 с — тяжёлое приземление)
            CreateBlock(environment.transform, "Ramp Low", new Vector3(-12, 0.75f, -3), new Vector3(3, 0.2f, 4.6f), Quaternion.Euler(-19, 0, 0), wall);
            CreateBlock(environment.transform, "Platform Low", new Vector3(-12, 0.75f, 2), new Vector3(4, 1.5f, 6), Quaternion.identity, wall);
            CreateBlock(environment.transform, "Ramp High", new Vector3(-12, 4.75f, 14.45f), new Vector3(3, 0.2f, 20f), Quaternion.Euler(-19, 0, 0), wall);
            CreateBlock(environment.transform, "Platform High", new Vector3(-12, 4f, 26.4f), new Vector3(4, 8, 5), Quaternion.identity, wall);

            // Ловушка из туториала (DamagePlayer): наносит игроку урон при касании
            GameObject damageTrap = CreateBlock(environment.transform, "Damage Trap", new Vector3(6, 0.05f, 4), new Vector3(2, 0.1f, 2), Quaternion.identity, trap);
            damageTrap.isStatic = false;
            damageTrap.layer = 0;
            damageTrap.GetComponent<BoxCollider>().isTrigger = true;
            damageTrap.AddComponent<DamagePlayer>();

            // Арена босса, площадка лифта
            BuildWorldGeometry(environment.transform, wall);

            // NavMesh для врагов — по геометрии Environment (как TestLocationBuilder оригинала)
            BakeNavMesh(environment);

            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            PrefabUtility.InstantiatePrefab(cameraPrefab);
            CreateWorldMusic();

            GameObject dummy = (GameObject)PrefabUtility.InstantiatePrefab(dummyPrefab);
            dummy.transform.position = new Vector3(0, 0, 5);
            dummy.transform.rotation = Quaternion.Euler(0, 180, 0);

            // Враг сидит в засаде за северной стеной (обойти её с края), лицом к стене
            GameObject enemyInstance = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab);
            enemyInstance.transform.position = new Vector3(0, 0, 21);
            enemyInstance.transform.rotation = Quaternion.Euler(0, 180, 0);

            // Подбираемый меч из оригинала (Gameplay/Items/Prefabs/Sword.prefab)
            GameObject pickUpPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SwordPickUpPath);
            if (pickUpPrefab != null)
            {
                GameObject pickUp = (GameObject)PrefabUtility.InstantiatePrefab(pickUpPrefab);
                pickUp.transform.position = new Vector3(-2f, 0f, 2.5f);
            }

            // Гуманоид, компаньон, босс, точка доступа, сундук, лифт, расходники, сохранение
            PlaceWorldContent(playerInstance);

            // HUD в стиле главного меню EIDOLON
            HUDBuilder.Build();

            EnsureFolder(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
        }

        static void BakeNavMesh(GameObject environment)
        {
            NavMeshSurface surface = environment.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            // Ловушка-триггер не режет NavMesh
            surface.BuildNavMesh();

            if (surface.navMeshData == null)
            {
                Debug.LogWarning("[PlayerSetupBuilder] NavMesh не запёкся — враги не смогут ходить.");
                return;
            }

            EnsureFolder(Path.GetDirectoryName(NavMeshPath));
            AssetDatabase.DeleteAsset(NavMeshPath);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
            EditorUtility.SetDirty(surface);
        }

        static GameObject CreateBlock(Transform parent, string name, Vector3 position, Vector3 scale, Quaternion rotation, Material material)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.layer = EnvironmentLayer;
            block.isStatic = true;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localRotation = rotation;
            block.transform.localScale = scale;
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
            return block;
        }

        static Material GetOrCreateMaterial(string materialName, Color color)
        {
            EnsureFolder(MaterialsFolder);
            string path = $"{MaterialsFolder}/{materialName}.mat";

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            material = new Material(shader);
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void AddSceneToBuildSettings(string path)
        {
            // Главное меню и пролог остаются первыми; дубли и сцены, которых уже нет на диске, убираются
            string name = Path.GetFileNameWithoutExtension(path);
            var scenes = EditorBuildSettings.scenes
                .Where(s => File.Exists(s.path) && Path.GetFileNameWithoutExtension(s.path) != name)
                .GroupBy(s => s.path).Select(g => g.First())
                .ToList();
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
        #endregion

        #region Helpers
        static void SetLayerRecursively(GameObject gameObject, int layer)
        {
            foreach (Transform child in gameObject.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = layer;
        }

        // Создаёт папку вместе с недостающими родителями
        static void EnsureFolder(string folder)
        {
            folder = folder.Replace('\\', '/');

            if (AssetDatabase.IsValidFolder(folder))
                return;

            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
        #endregion
    }
}
