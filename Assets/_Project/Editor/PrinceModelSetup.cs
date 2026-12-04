using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SG {
    // Игрок на модели «prince mixamo»: Tools ▸ SoulsLike ▸ Apply Prince Model To Player
    //  1) FBX → Humanoid (аватар из модели), без анимаций; материал M_Prince (URP Lit: цвет, нормали, металл/гладкость);
    //  2) в Player.prefab старая модель заменяется на prince: аниматор с тем же контроллером, PlayerAnimatorManager,
    //     PlayerWeaponSlotManager и слоты оружия переезжают; точки крепления оружия пересчитаны под оси костей Mixamo
    //     (оружие в руке держится так же, как на манекене); капсула и точка захвата цели — под рост модели;
    //  3) хитбоксы конечностей пересобираются по костям новой модели.
    // Повторный запуск безопасен.
    public static class PrinceModelSetup
    {
        public const string ModelPath = "Assets/_Project/Art/Models/prince mixamo.fbx";
        const string TexDir = "Assets/_Project/Art/Models/PrinceTextures";
        const string MaterialPath = TexDir + "/M_Prince.mat";
        const string PlayerPrefabPath = "Assets/_Project/Gameplay/Player/Prefabs/Player.prefab";
        const int ControllerLayer = 8;

        [MenuItem("Tools/SoulsLike/Apply Prince Model To Player")]
        public static void Apply()
        {
            Material mat = SetupMaterial();
            if (!SetupImporter(mat)) return;
            ApplyToPrefab(PlayerPrefabPath);
            AddShieldMount(PlayerPrefabPath);
            LimbHitboxBuilder.BuildHitboxes(PlayerPrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Prince] Игрок переведён на prince mixamo: " + PlayerPrefabPath);
        }

        // ------------------------------------------------------------ material
        static Material SetupMaterial()
        {
            Texture(TexDir + "/Prince_BaseColor.png", TextureImporterType.Default, true);
            Texture(TexDir + "/Prince_Normal.png", TextureImporterType.NormalMap, false);
            Texture(TexDir + "/Prince_MetallicSmoothness.png", TextureImporterType.Default, false);

            Material m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Prince" };
                AssetDatabase.CreateAsset(m, MaterialPath);
            }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/Prince_BaseColor.png"));
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/Prince_Normal.png"));
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/Prince_MetallicSmoothness.png"));
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Smoothness", 0.85f);
            m.SetFloat("_WorkflowMode", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Texture(string path, TextureImporterType type, bool srgb)
        {
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogWarning("[Prince] Нет текстуры " + path); return; }
            ti.textureType = type;
            ti.sRGBTexture = srgb;
            ti.alphaIsTransparency = false;
            ti.mipmapEnabled = true;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        // ------------------------------------------------------------ importer: humanoid
        static bool SetupImporter(Material mat)
        {
            ModelImporter mi = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (mi == null) { Debug.LogError("[Prince] Нет модели " + ModelPath); return false; }
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            // Без «запекания» осей: с ним модель разворачивается на 180° и не совпадает с разметкой аватара (Rig Error)
            mi.bakeAxisConversion = false;
            mi.humanDescription = new HumanDescription          // разметка заново, автоматически по костям Mixamo
            {
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
                armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0f, hasTranslationDoF = false,
            };
            mi.importAnimation = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.optimizeGameObjects = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Prince"), mat);
            mi.SaveAndReimport();

            if (Valid()) return true;

            // Автоматическая разметка не удалась — явная карта костей Mixamo
            mi.humanDescription = MixamoDescription(mi);
            mi.SaveAndReimport();
            if (Valid()) return true;
            Debug.LogError("[Prince] Не удалось собрать гуманоидный аватар для " + ModelPath);
            return false;
        }

        static bool Valid()
        {
            Avatar a = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            return a != null && a.isValid && a.isHuman;
        }

        static HumanDescription MixamoDescription(ModelImporter mi)
        {
            var map = new Dictionary<string, string>
            {
                {"Hips","Hips"},{"Spine","Spine"},{"Spine1","Chest"},{"Spine2","UpperChest"},{"Neck","Neck"},{"Head","Head"},
                {"LeftShoulder","LeftShoulder"},{"LeftArm","LeftUpperArm"},{"LeftForeArm","LeftLowerArm"},{"LeftHand","LeftHand"},
                {"RightShoulder","RightShoulder"},{"RightArm","RightUpperArm"},{"RightForeArm","RightLowerArm"},{"RightHand","RightHand"},
                {"LeftUpLeg","LeftUpperLeg"},{"LeftLeg","LeftLowerLeg"},{"LeftFoot","LeftFoot"},{"LeftToeBase","LeftToes"},
                {"RightUpLeg","RightUpperLeg"},{"RightLeg","RightLowerLeg"},{"RightFoot","RightFoot"},{"RightToeBase","RightToes"},
            };
            string[] fingers = { "Thumb", "Index", "Middle", "Ring", "Little" };
            string[] mix = { "Thumb", "Index", "Middle", "Ring", "Pinky" };
            string[] seg = { "Proximal", "Intermediate", "Distal" };
            foreach (string side in new[] { "Left", "Right" })
                for (int f = 0; f < 5; f++)
                    for (int s = 0; s < 3; s++)
                        map[side + "Hand" + mix[f] + (s + 1)] = side + " " + fingers[f] + " " + seg[s];

            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var human = new List<HumanBone>();
            var skeleton = new List<SkeletonBone>();
            foreach (Transform t in src.GetComponentsInChildren<Transform>(true))
            {
                skeleton.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });
                string key = t.name.Replace("mixamorig:", "");
                if (map.TryGetValue(key, out string hn))
                {
                    var hb = new HumanBone { boneName = t.name, humanName = hn };
                    hb.limit.useDefaultValues = true;
                    human.Add(hb);
                }
            }
            HumanDescription d = mi.humanDescription;
            d.human = human.ToArray();
            d.skeleton = skeleton.ToArray();
            d.upperArmTwist = 0.5f; d.lowerArmTwist = 0.5f; d.upperLegTwist = 0.5f; d.lowerLegTwist = 0.5f;
            d.armStretch = 0.05f; d.legStretch = 0.05f; d.feetSpacing = 0f; d.hasTranslationDoF = false;
            return d;
        }

        // ------------------------------------------------------------ prefab swap
        public static void ApplyToPrefab(string path) => ApplyModelToPrefab(path, ModelPath, "Prince", ControllerLayer);

        // Замена гуманоидной модели в префабе персонажа (игрок, компаньон…): скрипты с корня модели,
        // слоты оружия на новых костях, ссылки других компонентов. layer < 0 — слой прежней модели.
        public static void ApplyModelToPrefab(string path, string modelPath, string modelName, int layer)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Animator oldAnim = root.GetComponentsInChildren<Animator>(true).FirstOrDefault(a => a.gameObject != root);
                if (oldAnim == null || !oldAnim.isHuman) { Debug.LogError("[Prince] В " + path + " нет гуманоидной модели"); return; }
                GameObject oldModel = oldAnim.gameObject;

                // Слоты оружия старой модели: кость (гуманоидная) и точка крепления относительно неё
                var slots = new List<(HumanBodyBones bone, WeaponHolderSlot slot, Quaternion rel, Vector3 pos, float scale)>();
                foreach (WeaponHolderSlot s in oldModel.GetComponentsInChildren<WeaponHolderSlot>(true))
                {
                    HumanBodyBones hb = BoneOf(oldAnim, s.transform);
                    Transform bone = oldAnim.GetBoneTransform(hb);
                    Transform frame = s.parentOverride != null ? s.parentOverride : s.transform;
                    slots.Add((hb, s, Quaternion.Inverse(bone.rotation) * frame.rotation, bone.InverseTransformPoint(frame.position), frame.lossyScale.x));
                }

                // Поправки поворота: обе модели в одной гуманоидной позе (все мышцы в нуле)
                string oldPath = AssetDatabase.GetAssetPath(oldAnim.avatar);
                GameObject tOld = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(oldPath));
                GameObject tNew = (GameObject)Object.Instantiate(asset);
                Animator aOld = AnimatorOf(tOld); aOld.avatar = oldAnim.avatar; aOld.Rebind();
                Animator aNew = AnimatorOf(tNew); aNew.avatar = avatar; aNew.Rebind();
                MuscleZero(tOld, oldAnim.avatar); MuscleZero(tNew, avatar);
                float ratio = Height(aNew) / Mathf.Max(0.01f, Height(aOld));

                // Новая модель
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                model.name = modelName;
                int modelLayer = layer >= 0 ? layer : oldModel.layer;
                model.transform.SetSiblingIndex(oldModel.transform.GetSiblingIndex());
                model.transform.localPosition = oldModel.transform.localPosition;
                model.transform.localRotation = oldModel.transform.localRotation;
                model.transform.localScale = Vector3.one;
                Animator anim = AnimatorOf(model);
                anim.runtimeAnimatorController = oldAnim.runtimeAnimatorController;
                anim.avatar = avatar;
                anim.applyRootMotion = oldAnim.applyRootMotion;
                anim.updateMode = oldAnim.updateMode;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.Rebind();

                // Скрипты с корня модели (PlayerAnimatorManager, PlayerWeaponSlotManager …)
                var moved = new Dictionary<Object, Object> { { oldModel, model }, { oldModel.transform, model.transform }, { oldAnim, anim } };
                foreach (MonoBehaviour mb in oldModel.GetComponents<MonoBehaviour>())
                {
                    if (mb == null) continue;
                    Component c = model.AddComponent(mb.GetType());
                    EditorUtility.CopySerialized(mb, c);
                    moved[mb] = c;
                }

                // Слоты оружия на новых костях
                foreach (var s in slots)
                {
                    Transform oldBone = aOld.GetBoneTransform(s.bone), newBoneT = aNew.GetBoneTransform(s.bone);
                    Quaternion frameRot = oldBone.rotation * s.rel;
                    Vector3 worldOff = oldBone.TransformPoint(s.pos) - oldBone.position;
                    Quaternion newRel = Quaternion.Inverse(newBoneT.rotation) * frameRot;
                    Vector3 newPos = newBoneT.InverseTransformVector(worldOff * ratio);
                    float newScale = s.scale / Mathf.Max(1e-6f, newBoneT.lossyScale.x);

                    Transform bone = anim.GetBoneTransform(s.bone);
                    string side = s.slot.isLeftHandSlot ? "Left" : s.slot.isRightHandSlot ? "Right" : s.bone.ToString();
                    GameObject ov = new GameObject(side + " Hand Override");
                    ov.transform.SetParent(bone, false);
                    ov.transform.localPosition = newPos;
                    ov.transform.localRotation = newRel;
                    ov.transform.localScale = Vector3.one * newScale;

                    WeaponHolderSlot ns = bone.gameObject.AddComponent<WeaponHolderSlot>();
                    EditorUtility.CopySerialized(s.slot, ns);
                    ns.parentOverride = ov.transform;
                    ns.currentWeapon = null;
                    ns.currentWeaponModel = null;
                    moved[s.slot] = ns;
                }
                Object.DestroyImmediate(tOld);
                Object.DestroyImmediate(tNew);

                // Ссылки на объекты старой модели в остальных компонентах
                foreach (Component c in root.GetComponentsInChildren<Component>(true))
                {
                    if (c == null || c is Transform || c.transform.IsChildOf(oldModel.transform)) continue;
                    var so = new SerializedObject(c);
                    var it = so.GetIterator();
                    bool changed = false;
                    while (it.Next(true))
                    {
                        if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                        Object o = it.objectReferenceValue;
                        Transform t = o is Component oc ? oc.transform : o is GameObject og ? og.transform : null;
                        if (t == null || !t.IsChildOf(oldModel.transform)) continue;
                        if (moved.TryGetValue(o, out Object rep)) it.objectReferenceValue = rep;
                        else
                        {
                            HumanBodyBones hb = BoneOf(oldAnim, t);
                            Transform nb = hb != HumanBodyBones.LastBone ? anim.GetBoneTransform(hb) : null;
                            Object rep2 = null;
                            if (nb != null && o is GameObject) rep2 = nb.gameObject;
                            else if (nb != null && o is Transform) rep2 = nb;
                            it.objectReferenceValue = rep2;
                            if (it.objectReferenceValue == null) Debug.LogWarning($"[Prince] Ссылка {c.GetType().Name}.{it.propertyPath} указывала на старую модель — очищена");
                        }
                        changed = true;
                    }
                    if (changed) so.ApplyModifiedPropertiesWithoutUndo();
                }

                Object.DestroyImmediate(oldModel);
                SetLayer(model, modelLayer);

                foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.updateWhenOffscreen = false;
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }

                // Капсула и точка захвата цели — под рост модели
                // Рост — по самой модели в позе привязки (с волосами), от подошвы до макушки
                float h = 0f;
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                    h = Mathf.Max(h, r.bounds.max.y - root.transform.position.y);
                if (h < 0.5f) h = 1.8f;
                CharacterController cc = root.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.height = Mathf.Clamp(h, 1.5f, 2.2f);
                    cc.center = new Vector3(0f, cc.height / 2f, 0f);
                }
                Transform lockOn = root.transform.Find("Lock On Transform");
                if (lockOn != null) lockOn.localPosition = new Vector3(0f, Mathf.Clamp(h, 1.5f, 2.2f) * 0.75f, 0f);

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[Prince] Модель заменена, рост ≈ {h:0.00} м, слотов оружия: {slots.Count}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ------------------------------------------------------------ shield on the forearm
        const string ShieldItemPath = "Assets/_Project/Data/Items/Weapons/Shield.asset";

        [MenuItem("Tools/SoulsLike/Mount Shield On Forearm")]
        public static void MountShieldMenu()
        {
            AddShieldMount(PlayerPrefabPath);
            AssetDatabase.SaveAssets();
        }

        // Точка «Left Shield Mount» на предплечье: щит лежит вдоль руки, лицом наружу (со стороны тыльной стороны кисти),
        // центр — на 55 % от локтя к запястью, обратная сторона щита прилегает к руке.
        // Лицевая сторона — та, что дальше от точки хвата (рукоять за щитом).
        public static void AddShieldMount(string path)
        {
            WeaponItem shieldItem = AssetDatabase.LoadAssetAtPath<WeaponItem>(ShieldItemPath);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Animator anim = root.GetComponentsInChildren<Animator>(true).FirstOrDefault(a => a.gameObject != root);
                var inv = root.GetComponent<PlayerInventoryManager>();
                WeaponItem item = inv != null ? inv.weaponsInLeftHandSlots.FirstOrDefault(w => w != null && w.weaponType == WeaponType.Shield) : null;
                if (item == null) item = shieldItem;
                WeaponHolderSlot slot = root.GetComponentsInChildren<WeaponHolderSlot>(true).FirstOrDefault(x => x.isLeftHandSlot);
                if (anim == null || slot == null || item == null || item.weaponPrefab == null)
                { Debug.LogError("[Prince] Не найдены аниматор, левый слот или щит"); return; }

                Transform hand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
                Transform fore = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                Transform idx = anim.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
                Transform lit = anim.GetBoneTransform(HumanBodyBones.LeftLittleProximal);
                Transform grip = slot.parentOverride != null ? slot.parentOverride : slot.transform;

                Vector3 f = (hand.position - fore.position).normalized;                 // локоть → запястье
                Vector3 dorsal = idx != null && lit != null
                    ? Vector3.Cross(idx.position - hand.position, lit.position - hand.position).normalized
                    : Vector3.up;
                dorsal = (dorsal - Vector3.Dot(dorsal, f) * f).normalized;                // тыльная сторона, поперёк руки

                // Щит, как он сидел в кулаке
                GameObject tmp = (GameObject)Object.Instantiate(item.weaponPrefab, grip, false);
                tmp.transform.localPosition = Vector3.zero; tmp.transform.localRotation = Quaternion.identity; tmp.transform.localScale = Vector3.one;
                var pts = new List<Vector3>();
                foreach (MeshFilter mf in tmp.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null)
                        foreach (Vector3 v in mf.sharedMesh.vertices)
                            pts.Add(tmp.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
                foreach (SkinnedMeshRenderer smr in tmp.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.sharedMesh == null) continue;
                    var baked = new Mesh();
                    smr.BakeMesh(baked, true);
                    foreach (Vector3 v in baked.vertices)
                        pts.Add(tmp.transform.InverseTransformPoint(smr.transform.TransformPoint(v)));
                    Object.DestroyImmediate(baked);
                }
                if (pts.Count == 0) { Object.DestroyImmediate(tmp); Debug.LogError("[Prince] У щита нет меша"); return; }

                Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
                float Ext(Vector3 a) => pts.Max(p => Vector3.Dot(p, a)) - pts.Min(p => Vector3.Dot(p, a));
                Vector3 thin = axes.OrderBy(Ext).First();                                  // ось толщины = нормаль щита
                Vector3 c = Vector3.zero; foreach (Vector3 p in pts) c += p; c /= pts.Count;
                // Точка хвата — за щитом: лицевая сторона смотрит от неё к щиту
                Vector3 front = Vector3.Dot(c, thin) >= 0 ? thin : -thin;
                Vector3 upL = axes.Where(a => a != thin).OrderByDescending(Ext).First();      // длинная ось — вдоль руки
                float back = pts.Min(p => Vector3.Dot(p, front));
                Vector3 backCenter = c + front * (back - Vector3.Dot(c, front));            // центр обратной стороны
                float worldScale = tmp.transform.lossyScale.x;
                Object.DestroyImmediate(tmp);

                // Поворот: лицо щита → наружу, верх щита → к локтю
                Quaternion rot = Quaternion.LookRotation(dorsal, -f) * Quaternion.Inverse(Quaternion.LookRotation(front, upL));
                float bodyScale = Mathf.Clamp(Height(anim) / 1.6f, 0.5f, 2f);
                Vector3 onArm = Vector3.Lerp(fore.position, hand.position, 0.55f) + dorsal * 0.05f * bodyScale;
                Vector3 origin = onArm - rot * (backCenter * worldScale);

                Transform old = fore.Find("Left Shield Mount");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                GameObject mount = new GameObject("Left Shield Mount");
                mount.layer = ControllerLayer;
                mount.transform.SetParent(fore, true);
                mount.transform.position = origin;
                mount.transform.rotation = rot;
                mount.transform.localScale = Vector3.one * (worldScale / Mathf.Max(1e-6f, fore.lossyScale.x));
                slot.shieldOverride = mount.transform;
                EditorUtility.SetDirty(slot);

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("[Prince] Щит перенесён на предплечье (Left Shield Mount)");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // Превью: игрок с оружием в позе покоя, три ракурса → Temp/PrincePreview_*.png
        [MenuItem("Tools/SoulsLike/Render Player Preview")]
        public static void RenderPreview()
        {
            RenderPreviewOf(PlayerPrefabPath, "PrincePreview_");
            RenderPreviewOf(PlayerPrefabPath, "PrinceBlock_");
            const string old = "Assets/_Project/Gameplay/Player/Prefabs/_OldPlayerPreview.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(old) != null) RenderPreviewOf(old, "OldPreview_");
        }

        static void RenderPreviewOf(string prefabPath, string prefix)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var pru = new PreviewRenderUtility();
            try
            {
                GameObject go = (GameObject)Object.Instantiate(prefab);
                pru.AddSingleGO(go);
                Animator anim = go.GetComponentInChildren<Animator>();
                var inv = go.GetComponent<PlayerInventoryManager>();
                foreach (WeaponHolderSlot slot in go.GetComponentsInChildren<WeaponHolderSlot>(true))
                {
                    WeaponItem w = null;
                    if (slot.isRightHandSlot && inv.weaponsInRightHandSlots.Length > 0) w = inv.weaponsInRightHandSlots[0];
                    if (slot.isLeftHandSlot && inv.weaponsInLeftHandSlots.Length > 0) w = inv.weaponsInLeftHandSlots[0];
                    if (w == null || w.weaponPrefab == null) continue;
                    GameObject m = (GameObject)Object.Instantiate(w.weaponPrefab);
                    Transform parent = slot.shieldOverride != null && w.weaponType == WeaponType.Shield ? slot.shieldOverride
                                     : slot.parentOverride != null ? slot.parentOverride : slot.transform;
                    m.transform.SetParent(parent, false);
                    m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale = Vector3.one;
                }
                AnimationClip idle = anim.runtimeAnimatorController.animationClips
                    .Where(c => c.name.ToLower().Contains("idle")).OrderBy(c => c.name.Length).FirstOrDefault();
                if (idle != null) idle.SampleAnimation(anim.gameObject, idle.length * 0.3f);
                // Левая рука в позе блока (если такой клип есть) — поверх позы покоя
                AnimationClip block = anim.runtimeAnimatorController.animationClips
                    .Where(c => c.name.ToLower().Contains("block") && !c.name.ToLower().Contains("guard")).OrderBy(c => c.name.Length).FirstOrDefault();
                if (prefix.Contains("Block") && block != null) block.SampleAnimation(anim.gameObject, block.length * 0.5f);

                pru.camera.fieldOfView = 28f; pru.camera.nearClipPlane = 0.05f; pru.camera.farClipPlane = 50f;
                pru.camera.clearFlags = CameraClearFlags.SolidColor; pru.camera.backgroundColor = new Color(0.55f, 0.6f, 0.66f);
                pru.lights[0].intensity = 1.3f; pru.lights[0].transform.rotation = Quaternion.Euler(40f, -30f, 0f);
                pru.lights[1].intensity = 0.6f;
                pru.ambientColor = new Color(0.35f, 0.35f, 0.38f);
                var shots = new (string n, Vector3 pos, Vector3 look)[]
                {
                    ("front", new Vector3(1.6f, 1.4f, 3.6f), new Vector3(0f, 0.95f, 0f)),
                    ("side",  new Vector3(4.0f, 1.2f, 0.2f), new Vector3(0f, 0.95f, 0f)),
                    ("hands", new Vector3(0.9f, 1.3f, 1.6f), new Vector3(0f, 0.9f, 0.1f)),
                };
                foreach (var s in shots)
                {
                    pru.BeginStaticPreview(new Rect(0, 0, 900, 900));
                    pru.camera.transform.position = s.pos;
                    pru.camera.transform.LookAt(s.look);
                    pru.Render(true);
                    Texture2D tex = pru.EndStaticPreview();
                    System.IO.File.WriteAllBytes("Temp/" + prefix + s.n + ".png", tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                }
                Debug.Log("[Prince] Превью: Temp/" + prefix + "*.png (поза: " + (idle != null ? idle.name : "T-поза") + ")");
            }
            finally { pru.Cleanup(); }
        }

        static Animator AnimatorOf(GameObject g)
        {
            Animator a = g.GetComponent<Animator>();
            if (a == null) a = g.AddComponent<Animator>();
            return a;
        }

        static void MuscleZero(GameObject go, Avatar avatar)
        {
            var h = new HumanPoseHandler(avatar, go.transform);
            var pose = new HumanPose();
            h.GetHumanPose(ref pose);
            pose.bodyRotation = Quaternion.identity;
            for (int i = 0; i < pose.muscles.Length; i++) pose.muscles[i] = 0f;
            h.SetHumanPose(ref pose);
            h.Dispose();
        }

        static float Height(Animator a)
        {
            Transform head = a.GetBoneTransform(HumanBodyBones.Head), foot = a.GetBoneTransform(HumanBodyBones.LeftFoot);
            float footY = foot != null ? foot.position.y - 0.08f : a.transform.position.y;
            return head != null ? head.position.y + 0.12f - footY : 1.8f;
        }

        static HumanBodyBones BoneOf(Animator a, Transform t)
        {
            for (Transform cur = t; cur != null; cur = cur.parent)
                for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
                    if (a.GetBoneTransform((HumanBodyBones)i) == cur) return (HumanBodyBones)i;
            return HumanBodyBones.LastBone;
        }

        static void SetLayer(GameObject g, int layer)
        {
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }
    }
}
