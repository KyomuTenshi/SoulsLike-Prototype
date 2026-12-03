using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SG {
    // EP116: хитбоксы конечностей. Меч наносит урон, только если клинок коснулся тела (капсулы на костях),
    // а не большой капсулы персонажа. В туториале слои, матрица столкновений и капсулы настраиваются руками;
    // здесь — меню Tools → SoulsLike → Build Limb Hitboxes (запускается и при сборке префабов игрока и манекена).
    public static class LimbHitboxBuilder
    {
        public const string DamageableCharacterLayer = "Damageable Character";
        public const string DamageColliderLayer = "Damage Collider";

        const string HitboxPrefix = "Hitbox ";

        static readonly string[] CharacterPrefabs =
        {
            "Assets/_Project/Gameplay/Player/Prefabs/Player.prefab",
            "Assets/_Project/Gameplay/Testing/Prefabs/Training Dummy.prefab",
        };

        [MenuItem("Tools/SoulsLike/Build Limb Hitboxes")]
        public static void Build()
        {
            if (!SetupLayersAndMatrix())
                return;

            foreach (string path in CharacterPrefabs)
                BuildHitboxes(path);

            AssetDatabase.SaveAssets();
            Debug.Log("LimbHitboxBuilder: слои, матрица столкновений и хитбоксы готовы");
        }

        // Слои Damageable Character (11) и Damage Collider (14) и матрица столкновений между ними
        public static bool SetupLayersAndMatrix()
        {
            int damageable = EnsureLayer(DamageableCharacterLayer, 11);
            int damageCollider = EnsureLayer(DamageColliderLayer, 14);

            if (damageable < 0 || damageCollider < 0)
            {
                Debug.LogError("LimbHitboxBuilder: нет свободных слоёв для хитбоксов");
                return false;
            }

            SetupCollisionMatrix(damageable, damageCollider);
            return true;
        }

        // Слой с таким именем уже есть — берём его; нет — занимаем предпочтительный индекс или первый свободный
        static int EnsureLayer(string layerName, int preferredIndex)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0)
                return existing;

            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");

            int index = -1;
            if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(preferredIndex).stringValue))
            {
                index = preferredIndex;
            }
            else
            {
                for (int i = 8; i < layers.arraySize; i++)
                {
                    if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
                    {
                        index = i;
                        break;
                    }
                }
            }

            if (index < 0)
                return -1;

            layers.GetArrayElementAtIndex(index).stringValue = layerName;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            return index;
        }

        // Как в видео: хитбоксы сталкиваются только с оружием, оружие — только с хитбоксами.
        // Отличия: оружие задевает ещё слой Default (иначе мечом нельзя раскрыть иллюзорную стену)
        // и Environment (EP117: стрела на этом слое должна втыкаться в стены и пол).
        static void SetupCollisionMatrix(int damageable, int damageCollider)
        {
            int environment = LayerMask.NameToLayer("Environment");

            for (int layer = 0; layer < 32; layer++)
            {
                Physics.IgnoreLayerCollision(damageable, layer, layer != damageCollider);
                Physics.IgnoreLayerCollision(damageCollider, layer, layer != damageable && layer != 0 && layer != environment);
            }

            Object physicsSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset")[0];
            EditorUtility.SetDirty(physicsSettings);
        }

        public static void BuildHitboxes(string prefabPath)
        {
            int layer = LayerMask.NameToLayer(DamageableCharacterLayer);
            if (layer < 0)
            {
                if (!SetupLayersAndMatrix())
                    return;

                layer = LayerMask.NameToLayer(DamageableCharacterLayer);
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogWarning("LimbHitboxBuilder: не найден " + prefabPath);
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);

            try
            {
                Animator animator = root.GetComponentInChildren<Animator>(true);

                if (animator == null || !animator.isHuman)
                {
                    Debug.LogWarning("LimbHitboxBuilder: у " + prefabPath + " нет гуманоидного аниматора");
                    return;
                }

                // Пересборка: старые хитбоксы удаляются
                List<GameObject> old = new List<GameObject>();
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name.StartsWith(HitboxPrefix))
                        old.Add(child.gameObject);
                }
                foreach (GameObject o in old)
                    Object.DestroyImmediate(o);

                Transform Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone);

                Transform head = Bone(HumanBodyBones.Head);
                Transform neck = Bone(HumanBodyBones.Neck);
                Transform hips = Bone(HumanBodyBones.Hips);
                Transform spine = Bone(HumanBodyBones.Spine);
                Transform chest = Bone(HumanBodyBones.Chest);
                Transform footL = Bone(HumanBodyBones.LeftFoot);
                Transform footR = Bone(HumanBodyBones.RightFoot);

                // Радиусы заданы для роста ~1.75 м и масштабируются под модель
                float bodyScale = 1;
                if (head != null && footL != null)
                    bodyScale = Mathf.Clamp((head.position.y - footL.position.y) / 1.5f, 0.3f, 5f);

                Vector3 forward = root.transform.forward;
                Vector3 up = root.transform.up;

                // Туловище
                Add("Pelvis", hips, hips, spine != null ? spine.position : hips.position + up * 0.1f, 0.15f, bodyScale, layer);
                Transform upperTorso = chest != null ? chest : spine;
                if (spine != null && chest != null)
                    Add("Abdomen", spine, spine, chest.position, 0.14f, bodyScale, layer);
                if (upperTorso != null)
                    Add("Chest", upperTorso, upperTorso, neck != null ? neck.position : head.position, 0.17f, bodyScale, layer);

                // Голова: от основания черепа вверх
                if (head != null)
                {
                    Vector3 headUp = neck != null ? (head.position - neck.position).normalized : up;
                    Add("Head", head, head, head.position + headUp * 0.24f * bodyScale, 0.12f, bodyScale, layer);
                }

                // Руки: плечо и предплечье вместе с кистью
                AddLimb("Upper Arm L", Bone(HumanBodyBones.LeftUpperArm), Bone(HumanBodyBones.LeftLowerArm), 0.065f, bodyScale, layer, 0);
                AddLimb("Upper Arm R", Bone(HumanBodyBones.RightUpperArm), Bone(HumanBodyBones.RightLowerArm), 0.065f, bodyScale, layer, 0);
                AddLimb("Forearm L", Bone(HumanBodyBones.LeftLowerArm), Bone(HumanBodyBones.LeftHand), 0.055f, bodyScale, layer, 0.1f);
                AddLimb("Forearm R", Bone(HumanBodyBones.RightLowerArm), Bone(HumanBodyBones.RightHand), 0.055f, bodyScale, layer, 0.1f);

                // Ноги
                AddLimb("Thigh L", Bone(HumanBodyBones.LeftUpperLeg), Bone(HumanBodyBones.LeftLowerLeg), 0.09f, bodyScale, layer, 0);
                AddLimb("Thigh R", Bone(HumanBodyBones.RightUpperLeg), Bone(HumanBodyBones.RightLowerLeg), 0.09f, bodyScale, layer, 0);
                AddLimb("Calf L", Bone(HumanBodyBones.LeftLowerLeg), footL, 0.07f, bodyScale, layer, 0);
                AddLimb("Calf R", Bone(HumanBodyBones.RightLowerLeg), footR, 0.07f, bodyScale, layer, 0);

                // Стопа: до носка, если кости носка нет — вперёд на 15 см
                AddFoot("Foot L", footL, Bone(HumanBodyBones.LeftToes), forward, bodyScale, layer);
                AddFoot("Foot R", footR, Bone(HumanBodyBones.RightToes), forward, bodyScale, layer);

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void AddLimb(string name, Transform start, Transform end, float radius, float bodyScale, int layer, float extend)
        {
            if (start == null || end == null)
                return;

            Vector3 endPosition = end.position + (end.position - start.position).normalized * extend * bodyScale;
            Add(name, start, start, endPosition, radius, bodyScale, layer);
        }

        static void AddFoot(string name, Transform foot, Transform toes, Vector3 forward, float bodyScale, int layer)
        {
            if (foot == null)
                return;

            Vector3 end = toes != null ? toes.position + (toes.position - foot.position).normalized * 0.05f * bodyScale : foot.position + forward * 0.15f * bodyScale;
            Add(name, foot, foot, end, 0.055f, bodyScale, layer);
        }

        // Капсула от начала до конца сегмента; дочерний объект кости — следует за анимацией.
        // Триггер (в видео — обычный коллайдер): обычный коллайдер под Rigidbody персонажа стал бы частью его физического тела.
        static void Add(string name, Transform bone, Transform start, Vector3 end, float radius, float bodyScale, int layer)
        {
            if (bone == null || start == null)
                return;

            Vector3 from = start.position;
            Vector3 segment = end - from;
            float length = segment.magnitude;
            float worldRadius = radius * bodyScale;

            GameObject hitbox = new GameObject(HitboxPrefix + "(" + name + ")");
            hitbox.layer = layer;
            hitbox.transform.SetParent(bone, false);
            hitbox.transform.position = from + segment * 0.5f;
            hitbox.transform.rotation = length > 0.0001f ? Quaternion.FromToRotation(Vector3.up, segment / length) : Quaternion.identity;

            float scale = Mathf.Abs(hitbox.transform.lossyScale.x);
            if (scale < 0.0001f)
                scale = 1;

            CapsuleCollider capsule = hitbox.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.direction = 1;
            capsule.radius = worldRadius / scale;
            capsule.height = (length + worldRadius) / scale;
        }
    }
}
