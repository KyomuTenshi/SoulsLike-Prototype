using System.Collections.Generic;
using UnityEngine;

namespace SG {
    // Нет в оригинале (там шлейф — система частиц WeaponFX): шлейф клинка в стиле NieR — тонкая светлая лента
    // между основанием и острием, которая за доли секунды тает. Лента строится из положений клинка за последние
    // кадры. Включается вместе с коллайдером удара (DamageCollider), гаснет после удара.
    [DisallowMultipleComponent]
    public class NieRWeaponTrail : MonoBehaviour
    {
        [Tooltip("Сколько секунд живёт каждый отрезок ленты")]
        public float lifetime = 0.14f;
        [Tooltip("Цвет у острия (у основания лента прозрачнее)")]
        public Color tipColor = new Color(0.96f, 0.95f, 0.92f, 0.85f);
        public Color baseColor = new Color(0.96f, 0.95f, 0.92f, 0.05f);
        [Tooltip("С какой доли длины клинка начинается лента (0 — от рукояти)")]
        [Range(0f, 0.9f)] public float baseFraction = 0.25f;
        [Tooltip("Минимальное смещение острия, при котором добавляется новый отрезок, м")]
        public float minSegmentDistance = 0.02f;

        struct Sample
        {
            public Vector3 basePoint;
            public Vector3 tipPoint;
            public float time;
        }

        readonly List<Sample> samples = new List<Sample>();
        Vector3 localBase;
        Vector3 localTip;
        bool emitting;
        Mesh mesh;
        GameObject trailObject;
        static Material sharedMaterial;

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();

        void Awake()
        {
            MeasureBlade();

            trailObject = new GameObject("NieR Weapon Trail");
            // Лента в мировых координатах: объект не наследует движение оружия
            trailObject.hideFlags = HideFlags.DontSave;
            mesh = new Mesh { name = "NieR Weapon Trail" };
            mesh.MarkDynamic();
            trailObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = trailObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = TrailMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        void OnDestroy()
        {
            if (trailObject != null)
                Destroy(trailObject);
            if (mesh != null)
                Destroy(mesh);
        }

        static Material TrailMaterial()
        {
            if (sharedMaterial == null)
            {
                // Sprites/Default: прозрачность и цвет вершин работают и в URP
                sharedMaterial = new Material(Shader.Find("Sprites/Default")) { name = "NieR Weapon Trail" };
            }
            return sharedMaterial;
        }

        // Клинок — самая длинная ось модели; острие — дальний от рукояти (начала координат модели) конец
        void MeasureBlade()
        {
            Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;

            foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    continue;
                Bounds b = filter.sharedMesh.bounds;
                Matrix4x4 toLocal = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Encapsulate(ref bounds, ref hasBounds, toLocal.MultiplyPoint3x4(b.min));
                Encapsulate(ref bounds, ref hasBounds, toLocal.MultiplyPoint3x4(b.max));
            }

            foreach (SkinnedMeshRenderer skinned in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skinned.sharedMesh == null)
                    continue;
                Bounds b = skinned.sharedMesh.bounds;
                Matrix4x4 toLocal = transform.worldToLocalMatrix * skinned.transform.localToWorldMatrix;
                Encapsulate(ref bounds, ref hasBounds, toLocal.MultiplyPoint3x4(b.min));
                Encapsulate(ref bounds, ref hasBounds, toLocal.MultiplyPoint3x4(b.max));
            }

            if (!hasBounds)
            {
                localBase = Vector3.zero;
                localTip = Vector3.forward;
                return;
            }

            Vector3 size = bounds.size;
            int axis = size.x >= size.y && size.x >= size.z ? 0 : (size.y >= size.z ? 1 : 2);
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            Vector3 center = bounds.center;
            Vector3 endA = center; endA[axis] = min[axis];
            Vector3 endB = center; endB[axis] = max[axis];
            // Дальний от рукояти конец — острие
            bool bIsTip = endB.sqrMagnitude >= endA.sqrMagnitude;
            Vector3 hilt = bIsTip ? endA : endB;
            localTip = bIsTip ? endB : endA;
            localBase = Vector3.Lerp(hilt, localTip, baseFraction);
        }

        static void Encapsulate(ref Bounds bounds, ref bool hasBounds, Vector3 point)
        {
            if (!hasBounds)
            {
                bounds = new Bounds(point, Vector3.zero);
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(point);
            }
        }

        public void Begin()
        {
            emitting = true;
        }

        public void End()
        {
            emitting = false;
        }

        void LateUpdate()
        {
            float now = Time.time;

            if (emitting)
            {
                Vector3 basePoint = transform.TransformPoint(localBase);
                Vector3 tipPoint = transform.TransformPoint(localTip);

                if (samples.Count == 0 || (samples[samples.Count - 1].tipPoint - tipPoint).sqrMagnitude >= minSegmentDistance * minSegmentDistance)
                    samples.Add(new Sample { basePoint = basePoint, tipPoint = tipPoint, time = now });
            }

            samples.RemoveAll(s => now - s.time > lifetime);
            BuildMesh(now);
        }

        void BuildMesh(float now)
        {
            mesh.Clear();

            if (samples.Count < 2)
                return;

            vertices.Clear();
            colors.Clear();
            triangles.Clear();

            for (int i = 0; i < samples.Count; i++)
            {
                float fade = 1f - Mathf.Clamp01((now - samples[i].time) / lifetime);
                Color tip = tipColor; tip.a *= fade;
                Color bottom = baseColor; bottom.a *= fade;

                vertices.Add(samples[i].basePoint);
                vertices.Add(samples[i].tipPoint);
                colors.Add(bottom);
                colors.Add(tip);

                if (i > 0)
                {
                    int v = i * 2;
                    triangles.Add(v - 2); triangles.Add(v - 1); triangles.Add(v);
                    triangles.Add(v); triangles.Add(v - 1); triangles.Add(v + 1);
                    // Обратная сторона: лента видна с обеих сторон
                    triangles.Add(v); triangles.Add(v - 1); triangles.Add(v - 2);
                    triangles.Add(v + 1); triangles.Add(v - 1); triangles.Add(v);
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }
    }
}
