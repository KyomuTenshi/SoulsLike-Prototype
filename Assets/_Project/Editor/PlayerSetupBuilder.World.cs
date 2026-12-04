using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace SG
{
    // Новые механики в тестовой сцене: враг-гуманоид с мечом и щитом, компаньон-маг, босс с ареной и туманом,
    // точка доступа (сохранение), сундук, лифт, ядовитая лужа и расходники.
    // Префабы собирает Tools ▸ SoulsLike ▸ Build Player Prefab, расставляет — Build Test Location.
    public static partial class PlayerSetupBuilder
    {
        const string HumanoidPrefabPath = "Assets/_Project/Gameplay/Enemies/Prefabs/Humanoid Enemy.prefab";
        const string CompanionPrefabPath = "Assets/_Project/Gameplay/Enemies/Prefabs/Companion.prefab";
        const string BossPrefabPath = "Assets/_Project/Gameplay/Enemies/Prefabs/Boss.prefab";
        const string FogWallPath = "Assets/_Project/Gameplay/Environment/Prefabs/Fog Wall.prefab";
        const string FogWallEntrancePath = "Assets/_Project/Gameplay/Environment/Prefabs/Fog Wall Entrance.prefab";
        const string PoisonFXPath = "Assets/_Project/Data/Prefabs/VFX/Poison FX.prefab";
        const string BossFirePath = "Assets/_ThirdParty/VFXPACK_FIRE_WALLCOEUR/Prefab/VFX_GroundFire_Circle.prefab";

        // Арена босса — к востоку от стены East (x 14…28, z −10…10), вход — проём в западной стене
        const float ArenaWest = 14f;
        const float ArenaEast = 28f;
        const float ArenaHalfDepth = 10f;
        const float ArenaGateWidth = 4f;

        // Лифт — в юго-западном углу
        static readonly Vector3 ElevatorLow = new Vector3(-22f, 0f, -18f);
        static readonly Vector3 ElevatorHigh = new Vector3(-22f, 6f, -18f);

        #region Helpers
        // Поиск ассета по типу и точному имени (пути у скопированных ассетов — как в оригинале)
        static T FindAsset<T>(string assetName) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name} {assetName}"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != assetName)
                    continue;

                T asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null)
                    return asset;
            }

            Debug.LogWarning($"[PlayerSetupBuilder] Не найден {typeof(T).Name} «{assetName}»");
            return null;
        }

        // Префаб с компонентом T (подбираемые расходники, ядовитая лужа)
        static GameObject FindPrefabWith<T>(string nameContains) where T : Component
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab " + nameContains))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab != null && prefab.GetComponentInChildren<T>(true) != null)
                    return prefab;
            }

            return null;
        }

        static AudioClip[] LoadBlockSounds()
        {
            return AssetDatabase.FindAssets("t:AudioClip Block", new[] { SoundsFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(clip => clip != null)
                .OrderBy(clip => clip.name)
                .Take(4)
                .ToArray();
        }

        // Щит блокирует удержанием LB (Ctrl) — и у игрока, и у гуманоида
        static void EnsureShieldCanBlock(WeaponItem shield)
        {
            if (shield == null || shield.oh_hold_LB_Action != null)
                return;

            shield.oh_hold_LB_Action = FindAsset<BlockingAction>("Blocking Action");
            EditorUtility.SetDirty(shield);
        }

        static void SetRewards(EnemyStatsManager stats, int experience, int gold)
        {
            stats.experienceAwardedOnDeath = experience;
            stats.goldAwardedOnDeath = gold;
        }

        // Общая основа врага: капсула, менеджеры, точка захвата, NavMeshAgent, модель с аниматором
        static GameObject CreateEnemyBase(string name, int team, out EnemyManager enemy, out EnemyStatsManager stats, out EnemyInventoryManager inventory, out GameObject model, out GameObject statesObject)
        {
            RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);

            GameObject root = new GameObject(name);
            root.layer = CharacterLayer;

            AddCharacterController(root);
            AddKinematicRigidbody(root);

            stats = root.AddComponent<EnemyStatsManager>();
            enemy = root.AddComponent<EnemyManager>();
            EnemyEffectsManager effects = root.AddComponent<EnemyEffectsManager>();
            EnemyLocomotionManager locomotion = root.AddComponent<EnemyLocomotionManager>();
            inventory = root.AddComponent<EnemyInventoryManager>();
            CharacterSoundFXManager soundFX = root.AddComponent<CharacterSoundFXManager>();

            stats.teamIDNumber = team;
            stats.healthLevel = 10;

            enemy.movementSpeed = 5;
            enemy.rotationSpeed = 15;
            enemy.maximumAggroRadius = 4;
            enemy.detectionRadius = 20;
            enemy.minimumDetectionAngle = -50;
            enemy.maximumDetectionAngle = 50;
            enemy.allowAIToPerformCombos = true;
            enemy.comboLikelyHood = 50;

            locomotion.detectionLayer = 1 << CharacterLayer;

            effects.bloodSplatterFX = LoadBloodSplatter();
            effects.defaultPoisonParticleFX = AssetDatabase.LoadAssetAtPath<GameObject>(PoisonFXPath);
            soundFX.takingDamageSounds = LoadDamageSounds();
            soundFX.blockingSounds = LoadBlockSounds();

            enemy.lockOnTransform = AddLockOnTransform(root, 1.35f);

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

            statesObject = new GameObject("Enemy States");
            statesObject.transform.SetParent(root.transform, false);

            model = AddModel(root, controller);
            model.AddComponent<EnemyAnimatorManager>();
            EnemyWeaponSlotManager weaponSlotManager = model.AddComponent<EnemyWeaponSlotManager>();
            weaponSlotManager.unarmedWeapon = AssetDatabase.LoadAssetAtPath<WeaponItem>(UnarmedPath);

            return root;
        }
        #endregion

        #region Humanoid Enemy
        // EP112: гуманоид с мечом и щитом — блокирует щитом и уворачивается кувырком (без выносливости)
        static GameObject BuildHumanoidPrefab()
        {
            GameObject root = CreateEnemyBase("Humanoid Enemy", 1, out EnemyManager enemy, out EnemyStatsManager stats, out EnemyInventoryManager inventory, out GameObject model, out GameObject statesObject);
            root.AddComponent<EnemyCombatManager>();

            WeaponItem shield = AssetDatabase.LoadAssetAtPath<WeaponItem>(ShieldPath);
            EnsureShieldCanBlock(shield);

            stats.healthLevel = 14;
            SetRewards(stats, 120, 60);

            inventory.rightWeapon = AssetDatabase.LoadAssetAtPath<WeaponItem>(SwordPath);
            inventory.leftWeapon = shield;

            enemy.allowAIToPerformBlock = true;
            enemy.blockLikelyHood = 50;
            enemy.allowAIToPerformDodge = true;
            enemy.dodgeLikelyHood = 35;
            enemy.stoppingDistance = 1.2f;

            LayerMask characterMask = 1 << CharacterLayer;

            IdleStateHumanoid idle = AddState<IdleStateHumanoid>(statesObject, "Idle State Humanoid");
            PursueTargetStateHumanoid pursue = AddState<PursueTargetStateHumanoid>(statesObject, "Pursue Target State Humanoid");
            CombatStanceStateHumanoid combatStance = AddState<CombatStanceStateHumanoid>(statesObject, "Combat Stance State Humanoid");
            AttackStateHumanoid attack = AddState<AttackStateHumanoid>(statesObject, "Attack State Humanoid");
            RotateTowardsTargetState rotate = AddState<RotateTowardsTargetState>(statesObject, "Rotate Towards Target State");

            idle.pursueTargetState = pursue;
            idle.detectionLayer = characterMask;

            pursue.idleState = idle;
            pursue.combatStanceState = combatStance;
            pursue.rotateTowardsTargetState = rotate;

            combatStance.idleState = idle;
            combatStance.attackState = attack;
            combatStance.pursueTargetState = pursue;
            combatStance.enemyAttacks = new[]
            {
                AssetDatabase.LoadAssetAtPath<ItemBasedAttackAction>($"{EnemyActionsFolder}/Humanoid/Humanoid Light Attack.asset"),
                AssetDatabase.LoadAssetAtPath<ItemBasedAttackAction>($"{EnemyActionsFolder}/Humanoid/Humanoid Heavy Attack.asset"),
            }.Where(a => a != null).ToArray();

            attack.combatStanceState = combatStance;
            attack.pursueTargetState = pursue;
            attack.rotateTowardsTargetState = rotate;

            rotate.combatStanceState = combatStance;

            enemy.currentState = idle;

            AddWeaponHolderSlots(model);
            stats.enemyHealthBar = HUDBuilder.BuildEnemyHealthBar(root.transform, 2.15f);

            return SavePrefab(root, HumanoidPrefabPath);
        }
        #endregion

        #region Companion
        // EP118: союзник игрока (команда 0). Только магия: огненный шар во врага, лечение игрока
        static GameObject BuildCompanionPrefab()
        {
            GameObject root = CreateEnemyBase("Companion", 0, out EnemyManager enemy, out EnemyStatsManager stats, out _, out GameObject model, out GameObject statesObject);

            stats.healthLevel = 12;
            SetRewards(stats, 0, 0);

            enemy.maxDistanceFromCompanion = 10;
            enemy.returnDistanceFromCompanion = 3;
            enemy.stoppingDistance = 5f;

            LayerMask characterMask = 1 << CharacterLayer;

            CompanionStateIdle idle = AddState<CompanionStateIdle>(statesObject, "Companion State Idle");
            CompanionStateFollowHost follow = AddState<CompanionStateFollowHost>(statesObject, "Companion State Follow Host");
            CompanionStatePursueTarget pursue = AddState<CompanionStatePursueTarget>(statesObject, "Companion State Pursue Target");
            CompanionStateCombatStance combatStance = AddState<CompanionStateCombatStance>(statesObject, "Companion State Combat Stance");
            RotateTowardsTargetState rotate = AddState<RotateTowardsTargetState>(statesObject, "Rotate Towards Target State");

            idle.followHostState = follow;
            idle.pursueTargetState = pursue;
            idle.detectionLayer = characterMask;

            follow.idleState = idle;

            pursue.followHostState = follow;
            pursue.idleState = idle;
            pursue.combatStanceState = combatStance;
            pursue.rotateTowardsTargetState = rotate;

            rotate.combatStanceState = combatStance;

            combatStance.followHostState = follow;
            combatStance.idleState = idle;
            combatStance.pursueTargetState = pursue;
            combatStance.attackSpell = FindAsset<ProjectileSpell>("Fire Ball");
            combatStance.healSpell = FindAsset<HealingSpell>("Heal Player");

            enemy.currentState = idle;

            CompanionSpellCaster caster = root.AddComponent<CompanionSpellCaster>();
            caster.castPoint = model.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);

            // Оружия нет, но слоты нужны: без них «кулаки» не грузятся
            AddWeaponHolderSlots(model);
            stats.enemyHealthBar = HUDBuilder.BuildEnemyHealthBar(root.transform, 2.15f);

            return SavePrefab(root, CompanionPrefabPath);
        }
        #endregion

        #region Boss
        // EP120–121: босс — обычный враг с полоской внизу экрана и второй фазой (огонь на мече, новые атаки)
        static GameObject BuildBossPrefab()
        {
            GameObject root = CreateEnemyBase("Boss", 1, out EnemyManager enemy, out EnemyStatsManager stats, out EnemyInventoryManager inventory, out GameObject model, out GameObject statesObject);

            stats.isBoss = true;
            stats.healthLevel = 45;
            SetRewards(stats, 600, 400);

            EnemyBossManager boss = root.AddComponent<EnemyBossManager>();
            boss.bossName = "Warden of the Ashen Gate";
            boss.particleFX = AssetDatabase.LoadAssetAtPath<GameObject>(BossFirePath);

            inventory.rightWeapon = AssetDatabase.LoadAssetAtPath<WeaponItem>(ButcherSwordPath);

            enemy.detectionRadius = 9;
            enemy.maximumAggroRadius = 4.5f;

            LayerMask characterMask = 1 << CharacterLayer;

            IdleState idle = AddState<IdleState>(statesObject, "Idle State");
            PursueTargetState pursue = AddState<PursueTargetState>(statesObject, "Pursue Target State");
            BossCombatStanceState combatStance = AddState<BossCombatStanceState>(statesObject, "Boss Combat Stance State");
            AttackState attack = AddState<AttackState>(statesObject, "Attack State");
            RotateTowardsTargetState rotate = AddState<RotateTowardsTargetState>(statesObject, "Rotate Towards Target State");

            idle.pursueTargetState = pursue;
            idle.detectionLayer = characterMask;

            pursue.combatStanceState = combatStance;
            pursue.rotateTowardsTargetState = rotate;
            pursue.loseTargetDistance = 30;

            combatStance.attackState = attack;
            combatStance.pursueTargetState = pursue;
            combatStance.enemyAttacks = new[]
            {
                AssetDatabase.LoadAssetAtPath<EnemyAttackAction>($"{EnemyActionsFolder}/Attack 01.asset"),
                AssetDatabase.LoadAssetAtPath<EnemyAttackAction>($"{EnemyActionsFolder}/Attack 02.asset"),
            }.Where(a => a != null).ToArray();
            combatStance.secondPhaseAttacks = new[]
            {
                AssetDatabase.LoadAssetAtPath<EnemyAttackAction>($"{EnemyActionsFolder}/Second Phase Attack 01.asset"),
                AssetDatabase.LoadAssetAtPath<EnemyAttackAction>($"{EnemyActionsFolder}/Second Phase Attack 02.asset"),
            }.Where(a => a != null).ToArray();
            combatStance.circlingDistance = 3f;
            combatStance.circlingDistanceTolerance = 0.5f;

            attack.combatStanceState = combatStance;
            attack.pursueTargetState = pursue;
            attack.rotateTowardsTargetState = rotate;

            rotate.combatStanceState = combatStance;

            enemy.currentState = idle;

            Transform rightHand = model.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            if (rightHand != null)
                rightHand.gameObject.AddComponent<WeaponHolderSlot>().isRightHandSlot = true;

            // Босс крупнее обычного врага
            root.transform.localScale = Vector3.one * 1.3f;

            return SavePrefab(root, BossPrefabPath);
        }
        #endregion

        #region Scene: geometry
        // Стены арены и башня лифта — внутри Environment, чтобы попасть в NavMesh
        static void BuildWorldGeometry(Transform environment, Material wall)
        {
            float gateHalf = ArenaGateWidth / 2f;
            float sideLength = ArenaHalfDepth - gateHalf;
            float arenaWidth = ArenaEast - ArenaWest;

            CreateBlock(environment, "Arena Wall West North", new Vector3(ArenaWest, 2.5f, gateHalf + sideLength / 2f), new Vector3(1, 5, sideLength), Quaternion.identity, wall);
            CreateBlock(environment, "Arena Wall West South", new Vector3(ArenaWest, 2.5f, -gateHalf - sideLength / 2f), new Vector3(1, 5, sideLength), Quaternion.identity, wall);
            CreateBlock(environment, "Arena Wall East", new Vector3(ArenaEast, 2.5f, 0), new Vector3(1, 5, ArenaHalfDepth * 2f), Quaternion.identity, wall);
            CreateBlock(environment, "Arena Wall North", new Vector3((ArenaWest + ArenaEast) / 2f, 2.5f, ArenaHalfDepth), new Vector3(arenaWidth + 1, 5, 1), Quaternion.identity, wall);
            CreateBlock(environment, "Arena Wall South", new Vector3((ArenaWest + ArenaEast) / 2f, 2.5f, -ArenaHalfDepth), new Vector3(arenaWidth + 1, 5, 1), Quaternion.identity, wall);

            // Верхняя площадка лифта: лифт поднимает на 6 м
            CreateBlock(environment, "Elevator Upper Landing", new Vector3(ElevatorLow.x, ElevatorHigh.y / 2f, ElevatorLow.z - 4.5f), new Vector3(3, ElevatorHigh.y, 6), Quaternion.identity, wall);
        }
        #endregion

        #region Scene: content
        static void PlaceWorldContent(GameObject player)
        {
            GameObject content = new GameObject("World");

            BuildSaveSystem(content.transform);

            GameObject humanoidPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HumanoidPrefabPath) ?? BuildHumanoidPrefab();
            GameObject companionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CompanionPrefabPath) ?? BuildCompanionPrefab();
            GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath) ?? BuildBossPrefab();

            // Гуманоид с мечом и щитом стоит на юге, лицом к игроку
            if (humanoidPrefab != null)
            {
                GameObject humanoid = (GameObject)PrefabUtility.InstantiatePrefab(humanoidPrefab);
                humanoid.transform.SetPositionAndRotation(new Vector3(-2f, 0f, -20f), Quaternion.identity);
            }

            // Компаньон рядом с игроком; хозяин — игрок на сцене
            if (companionPrefab != null)
            {
                GameObject companion = (GameObject)PrefabUtility.InstantiatePrefab(companionPrefab);
                companion.transform.SetPositionAndRotation(new Vector3(1.8f, 0f, -1.5f), Quaternion.identity);
                EnemyManager companionManager = companion.GetComponent<EnemyManager>();
                companionManager.companion = player.GetComponent<PlayerManager>();
                EditorUtility.SetDirty(companionManager);
            }

            BuildBossArena(content.transform, bossPrefab);
            BuildAccessPoint(content.transform, new Vector3(-6f, 0f, -8f));
            BuildChest(content.transform, new Vector3(7f, 0f, -12f));
            BuildElevator(content.transform);
            BuildPoisonSurface(content.transform, new Vector3(2f, 0f, -14f));
            BuildConsumablePickUps(content.transform);
        }

        // WorldSaveGameManager (F5 — сохранить, F9 — загрузить) и база предметов для сохранения
        static void BuildSaveSystem(Transform parent)
        {
            GameObject saveObject = new GameObject("World Save Game Manager");
            saveObject.transform.SetParent(parent, false);
            saveObject.AddComponent<WorldSaveGameManager>();

            WorldItemDataBase database = saveObject.AddComponent<WorldItemDataBase>();
            database.weaponItems = new[] { SwordPath, ShieldPath, ButcherSwordPath }
                .Select(path => AssetDatabase.LoadAssetAtPath<WeaponItem>(path))
                .Where(weapon => weapon != null)
                .ToList();

            // Уникальные ID для сохранения (0 — не задан)
            HashSet<int> used = new HashSet<int>();
            int nextID = 1;
            foreach (WeaponItem weapon in database.weaponItems)
            {
                if (weapon.itemID > 0 && used.Add(weapon.itemID))
                    continue;

                while (used.Contains(nextID))
                    nextID++;

                weapon.itemID = nextID;
                used.Add(nextID);
                EditorUtility.SetDirty(weapon);
            }

            // Тестовая сцена не сохраняется (сохранение перезагружает её)
            GameObject accessPointHint = new GameObject("Save: Access Point or F5 / F9");
            accessPointHint.transform.SetParent(parent, false);
        }

        static void BuildBossArena(Transform parent, GameObject bossPrefab)
        {
            GameObject arena = new GameObject("Boss Arena");
            arena.transform.SetParent(parent, false);

            WorldEventManager worldEvents = arena.AddComponent<WorldEventManager>();
            worldEvents.fogWalls = new List<FogWall>();

            Vector3 gate = new Vector3(ArenaWest, 0f, 0f);
            // Вперёд (+x) — внутрь арены: так PassThroughFogWall понимает, с какой стороны игрок
            Quaternion intoArena = Quaternion.LookRotation(Vector3.right);

            GameObject entrancePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FogWallEntrancePath);
            if (entrancePrefab != null)
            {
                GameObject entrance = (GameObject)PrefabUtility.InstantiatePrefab(entrancePrefab, arena.transform);
                entrance.transform.SetPositionAndRotation(gate, intoArena);
            }

            GameObject fogPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FogWallPath);
            if (fogPrefab != null)
            {
                GameObject fog = (GameObject)PrefabUtility.InstantiatePrefab(fogPrefab, arena.transform);
                fog.transform.SetPositionAndRotation(gate, intoArena);
                FogWall fogWall = fog.GetComponentInChildren<FogWall>(true);
                if (fogWall != null)
                    worldEvents.fogWalls.Add(fogWall);
            }

            // Шаг за туман — бой начинается
            GameObject trigger = new GameObject("Event Collider Begin Boss Fight");
            trigger.transform.SetParent(arena.transform, false);
            trigger.transform.position = new Vector3(ArenaWest + 2.5f, 1f, 0f);
            BoxCollider box = trigger.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.5f, 2f, ArenaGateWidth + 1f);
            trigger.AddComponent<EventColliderBeginBossFight>();

            if (bossPrefab != null)
            {
                GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, arena.transform);
                boss.transform.SetPositionAndRotation(new Vector3(ArenaEast - 4f, 0f, 0f), Quaternion.LookRotation(Vector3.left));
                worldEvents.boss = boss.GetComponent<EnemyBossManager>();
            }
        }

        // Точка доступа (NieR): камень с кристаллом; свечение включается при активации
        static void BuildAccessPoint(Transform parent, Vector3 position)
        {
            Material stone = GetOrCreateMaterial("M_Access_Point", new Color(0.32f, 0.33f, 0.38f));
            Material glow = GetOrCreateMaterial("M_Access_Point_Glow", new Color(0.92f, 0.9f, 0.82f));

            GameObject accessPoint = new GameObject("Access Point");
            accessPoint.transform.SetParent(parent, false);
            accessPoint.transform.position = position;

            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Pillar";
            pillar.transform.SetParent(accessPoint.transform, false);
            pillar.transform.localPosition = new Vector3(0, 0.6f, 0);
            pillar.transform.localScale = new Vector3(0.5f, 0.6f, 0.5f);
            pillar.GetComponent<Renderer>().sharedMaterial = stone;

            GameObject flames = new GameObject("Bonfire Flames");
            flames.transform.SetParent(accessPoint.transform, false);
            GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystal.name = "Crystal";
            Object.DestroyImmediate(crystal.GetComponent<Collider>());
            crystal.transform.SetParent(flames.transform, false);
            crystal.transform.localPosition = new Vector3(0, 1.6f, 0);
            crystal.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            crystal.transform.localScale = Vector3.one * 0.35f;
            crystal.GetComponent<Renderer>().sharedMaterial = glow;
            Light light = flames.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.95f, 0.92f, 0.8f);
            light.range = 5f;
            light.intensity = 2f;
            flames.transform.localPosition = Vector3.zero;

            accessPoint.tag = "Interactable";
            SphereCollider interactCollider = accessPoint.AddComponent<SphereCollider>();
            interactCollider.isTrigger = true;
            interactCollider.center = new Vector3(0, 1f, 0);
            interactCollider.radius = 0.8f;

            BonfireInteractable bonfire = accessPoint.AddComponent<BonfireInteractable>();
            bonfire.fireFX = flames;
            bonfire.radius = 1f;
            bonfire.bonfireActivationSoundFX = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/UI_Stamp.wav");
            bonfire.saveSoundFX = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/UI_Confirm.wav");
        }

        // Сундук из блоков: крышка на шарнире у задней кромки, внутри — Butcher Sword
        static void BuildChest(Transform parent, Vector3 position)
        {
            Material wood = GetOrCreateMaterial("M_Chest", new Color(0.42f, 0.27f, 0.16f));

            GameObject chest = new GameObject("Chest");
            chest.transform.SetParent(parent, false);
            chest.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.left));

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(chest.transform, false);
            body.transform.localPosition = new Vector3(0, 0.3f, 0);
            body.transform.localScale = new Vector3(1.2f, 0.6f, 0.7f);
            body.GetComponent<Renderer>().sharedMaterial = wood;

            // Шарнир — задняя верхняя кромка (сундук смотрит на −x, игрок стоит перед ним)
            GameObject hinge = new GameObject("Lid Hinge");
            hinge.transform.SetParent(chest.transform, false);
            hinge.transform.localPosition = new Vector3(0, 0.6f, -0.35f);
            GameObject lid = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lid.name = "Lid";
            Object.DestroyImmediate(lid.GetComponent<Collider>());
            lid.transform.SetParent(hinge.transform, false);
            lid.transform.localPosition = new Vector3(0, 0.08f, 0.35f);
            lid.transform.localScale = new Vector3(1.24f, 0.16f, 0.72f);
            lid.GetComponent<Renderer>().sharedMaterial = wood;

            GameObject standing = new GameObject("Player Standing Position");
            standing.transform.SetParent(chest.transform, false);
            standing.transform.localPosition = new Vector3(0, 0, 1.1f);

            GameObject spawnPoint = new GameObject("Item Spawn Point");
            spawnPoint.transform.SetParent(chest.transform, false);
            spawnPoint.transform.localPosition = new Vector3(0, 0.7f, 0);

            chest.tag = "Interactable";
            SphereCollider interactCollider = chest.AddComponent<SphereCollider>();
            interactCollider.isTrigger = true;
            interactCollider.center = new Vector3(0, 0.5f, 0.4f);
            interactCollider.radius = 0.7f;

            OpenChest openChest = chest.AddComponent<OpenChest>();
            openChest.interactableText = "Open Chest";
            openChest.radius = 1f;
            openChest.lid = hinge.transform;
            openChest.playerStandingPosition = standing.transform;
            openChest.itemSpawnPoint = spawnPoint.transform;
            openChest.itemSpawner = AssetDatabase.LoadAssetAtPath<GameObject>(SwordPickUpPath);
            openChest.itemInChest = AssetDatabase.LoadAssetAtPath<WeaponItem>(ButcherSwordPath);
        }

        // EP140: лифт — встал на платформу, она едет вверх на 6 м (или вниз)
        static void BuildElevator(Transform parent)
        {
            Material metal = GetOrCreateMaterial("M_Elevator", new Color(0.36f, 0.36f, 0.4f));
            Material red = GetOrCreateMaterial("M_Damage_Trap", new Color(0.7f, 0.15f, 0.12f));

            GameObject elevator = new GameObject("Elevator");
            elevator.transform.SetParent(parent, false);
            elevator.transform.position = ElevatorLow;

            GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = "Platform";
            platform.layer = EnvironmentLayer;
            platform.transform.SetParent(elevator.transform, false);
            platform.transform.localPosition = new Vector3(0, -0.15f, 0);
            platform.transform.localScale = new Vector3(3f, 0.3f, 3f);
            platform.GetComponent<Renderer>().sharedMaterial = metal;

            GameObject button = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            button.name = "Button";
            Object.DestroyImmediate(button.GetComponent<Collider>());
            button.transform.SetParent(elevator.transform, false);
            button.transform.localPosition = new Vector3(0, 0.03f, 0);
            button.transform.localScale = new Vector3(0.6f, 0.03f, 0.6f);
            button.GetComponent<Renderer>().sharedMaterial = red;

            BoxCollider trigger = elevator.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0, 1f, 0);
            trigger.size = new Vector3(2.6f, 2f, 2.6f);

            ElevatorInteractable elevatorInteractable = elevator.AddComponent<ElevatorInteractable>();
            elevatorInteractable.interactableText = "";
            elevatorInteractable.radius = 0f;
            elevatorInteractable.Setup(trigger, ElevatorHigh, ElevatorLow, button.transform);
            EditorUtility.SetDirty(elevatorInteractable);
        }

        // Ядовитая лужа из оригинала (префаб Poison Surface); если префаба нет — плоский триггер
        static void BuildPoisonSurface(Transform parent, Vector3 position)
        {
            GameObject prefab = FindPrefabWith<PoisonSurface>("Poison Surface");
            GameObject poison;

            if (prefab != null)
            {
                poison = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            }
            else
            {
                poison = GameObject.CreatePrimitive(PrimitiveType.Cube);
                poison.name = "Poison Surface";
                poison.transform.SetParent(parent, false);
                poison.transform.localScale = new Vector3(3f, 0.05f, 3f);
                poison.GetComponent<BoxCollider>().isTrigger = true;
                poison.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("M_Poison", new Color(0.35f, 0.5f, 0.2f));
                poison.AddComponent<PoisonSurface>();
            }

            poison.transform.position = position;
        }

        // Фляга, бомбы и мох лежат у точки доступа
        static void BuildConsumablePickUps(Transform parent)
        {
            string[] names = { "Estus Flask", "Fire Bomb", "Purple Moss Clump" };

            for (int i = 0; i < names.Length; i++)
            {
                ConsumableItem item = FindAsset<ConsumableItem>(names[i]);
                if (item == null)
                    continue;

                Vector3 position = new Vector3(-9f + i * 1.5f, 0f, -10f);
                GameObject prefab = FindPrefabWith<ConsumablePickUp>(names[i]);
                GameObject pickUp;

                if (prefab != null)
                {
                    pickUp = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                }
                else
                {
                    pickUp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    pickUp.name = names[i] + " Pick Up";
                    pickUp.transform.SetParent(parent, false);
                    pickUp.transform.localScale = Vector3.one * 0.3f;
                    pickUp.GetComponent<SphereCollider>().isTrigger = true;
                    pickUp.tag = "Interactable";
                    pickUp.AddComponent<ConsumablePickUp>();
                }

                pickUp.transform.position = position + Vector3.up * 0.2f;

                ConsumablePickUp consumablePickUp = pickUp.GetComponentInChildren<ConsumablePickUp>();
                consumablePickUp.consumable = item;
                consumablePickUp.amount = 3;
                if (string.IsNullOrEmpty(consumablePickUp.interactableText))
                    consumablePickUp.interactableText = "Pick Up";
                EditorUtility.SetDirty(consumablePickUp);
            }
        }
        #endregion
    }
}
