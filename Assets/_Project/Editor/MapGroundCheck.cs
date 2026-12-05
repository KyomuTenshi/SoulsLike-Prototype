using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SG {
    // Tools/SoulsLike/Debug/Check Map Ground — отчёт в Temp/map_ground.txt: объекты карты с коллайдерами и без,
    // и сетка лучей сверху вниз — где под ногами есть земля, а где игрок провалится.
    public static class MapGroundCheck
    {
        [MenuItem("Tools/SoulsLike/Debug/Check Map Ground")]
        public static void Check()
        {
            var sb = new StringBuilder();
            GameObject map = null;
            foreach (GameObject r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (r.name.StartsWith("map")) map = r;
            if (map == null) { File.WriteAllText(Out, "no map root"); return; }

            Bounds b = new Bounds(map.transform.position, Vector3.zero);
            foreach (Renderer r in map.GetComponentsInChildren<Renderer>(true))
            {
                b.Encapsulate(r.bounds);
                Collider c = r.GetComponent<Collider>();
                MeshFilter mf = r.GetComponent<MeshFilter>();
                string mesh = mf != null && mf.sharedMesh != null ? $"{mf.sharedMesh.name} v{mf.sharedMesh.vertexCount} readable={mf.sharedMesh.isReadable}" : "-";
                sb.AppendLine($"{r.name,-28} layer={r.gameObject.layer} active={r.gameObject.activeInHierarchy} col={(c == null ? "NONE" : c.GetType().Name + (c.enabled ? "" : "(off)"))} size={r.bounds.size} mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")} scale={r.transform.lossyScale} {mesh}");
            }
            sb.Insert(0, $"map root={map.name} pos={map.transform.position} scale={map.transform.lossyScale} bounds={b}\n");

            Physics.SyncTransforms();
            int hit = 0, miss = 0, n = 30;
            var grid = new StringBuilder();
            for (int z = n - 1; z >= 0; z--)
            {
                for (int x = 0; x < n; x++)
                {
                    Vector3 p = new Vector3(Mathf.Lerp(b.min.x, b.max.x, (x + 0.5f) / n), b.max.y + 5f, Mathf.Lerp(b.min.z, b.max.z, (z + 0.5f) / n));
                    bool h = Physics.Raycast(p, Vector3.down, out RaycastHit rh, b.size.y + 50f, ~0, QueryTriggerInteraction.Ignore);
                    if (h) hit++; else miss++;
                    grid.Append(h ? (rh.collider.transform.IsChildOf(map.transform) ? '#' : 'o') : '.');
                }
                grid.AppendLine();
            }
            sb.AppendLine($"\nraycast grid {n}x{n}: hit={hit} miss={miss}  (# map collider, o other collider, . nothing)");
            sb.Append(grid);

            PlayerManager pm = Object.FindAnyObjectByType<PlayerManager>();
            if (pm != null)
            {
                Vector3 pp = pm.transform.position;
                bool g = Physics.Raycast(pp + Vector3.up, Vector3.down, out RaycastHit gh, 50f, ~0, QueryTriggerInteraction.Ignore);
                sb.AppendLine($"\nplayer pos={pp} ground={(g ? gh.collider.name + " at y=" + gh.point.y : "NONE")}");
            }
            File.WriteAllText(Out, sb.ToString());
            Debug.Log("[Map] Отчёт: " + Out);
        }

        // Где стоит игрок: низ контроллера, ступни модели, коллайдеры и видимые поверхности под ним
        [MenuItem("Tools/SoulsLike/Debug/Report Player Ground")]
        public static void ReportPlayer()
        {
            var sb = new StringBuilder();
            PlayerManager pm = Object.FindAnyObjectByType<PlayerManager>();
            if (pm == null) { File.WriteAllText(PlayerOut, "no player"); return; }
            Transform t = pm.transform;
            CharacterController cc = pm.GetComponent<CharacterController>();
            sb.AppendLine($"playing={Application.isPlaying} player pos={t.position:F3} scale={t.lossyScale}");
            if (cc != null)
                sb.AppendLine($"CC center={cc.center} height={cc.height} radius={cc.radius} skin={cc.skinWidth} step={cc.stepOffset} bottomY={(t.position.y + (cc.center.y - cc.height / 2f) * t.lossyScale.y):F3} grounded={cc.isGrounded}");
            Animator a = pm.GetComponentInChildren<Animator>();
            if (a != null && a.isHuman)
            {
                Transform lf = a.GetBoneTransform(HumanBodyBones.LeftToes) ?? a.GetBoneTransform(HumanBodyBones.LeftFoot);
                Transform rf = a.GetBoneTransform(HumanBodyBones.RightToes) ?? a.GetBoneTransform(HumanBodyBones.RightFoot);
                Transform hips = a.GetBoneTransform(HumanBodyBones.Hips);
                sb.AppendLine($"model={a.name} localPos={a.transform.localPosition:F3} footL={(lf ? lf.position.y : 0):F3} footR={(rf ? rf.position.y : 0):F3} hips={(hips ? hips.position.y : 0):F3}");
            }
            foreach (RaycastHit h in Physics.RaycastAll(t.position + Vector3.up * 3f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore))
                sb.AppendLine($"  collider hit {h.collider.name} ({h.collider.GetType().Name}, layer {h.collider.gameObject.layer}, root {h.collider.transform.root.name}) y={h.point.y:F3}");

            // видимые поверхности: пересечение луча с треугольниками мешей рядом
            Ray ray = new Ray(t.position + Vector3.up * 3f, Vector3.down);
            foreach (MeshFilter mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf.sharedMesh == null) continue;
                Renderer r = mf.GetComponent<Renderer>();
                if (r == null || !r.enabled || !r.bounds.IntersectRay(ray)) continue;
                if (mf.transform.IsChildOf(t)) continue;
                Mesh m = mf.sharedMesh;
                Vector3[] v = m.vertices;
                Matrix4x4 w = mf.transform.localToWorldMatrix;
                for (int sub = 0; sub < m.subMeshCount; sub++)
                {
                    int[] tri = m.GetTriangles(sub);
                    float best = float.MaxValue;
                    for (int i = 0; i < tri.Length; i += 3)
                    {
                        Vector3 p0 = w.MultiplyPoint3x4(v[tri[i]]), p1 = w.MultiplyPoint3x4(v[tri[i + 1]]), p2 = w.MultiplyPoint3x4(v[tri[i + 2]]);
                        if (Hit(ray, p0, p1, p2, out float d) && d < 10f)
                        {
                            float y = ray.origin.y - d;
                            sb.AppendLine($"  visible {mf.name} sub{sub} mat={(sub < r.sharedMaterials.Length && r.sharedMaterials[sub] ? r.sharedMaterials[sub].name : "-")} y={y:F3}");
                        }
                    }
                }
            }
            File.WriteAllText(PlayerOut, sb.ToString());
        }

        static bool Hit(Ray r, Vector3 a, Vector3 b, Vector3 c, out float t)
        {
            t = 0;
            Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(r.direction, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-8f) return false;
            float inv = 1f / det;
            Vector3 s = r.origin - a;
            float u = Vector3.Dot(s, p) * inv;
            if (u < 0 || u > 1) return false;
            Vector3 q = Vector3.Cross(s, e1);
            float vv = Vector3.Dot(r.direction, q) * inv;
            if (vv < 0 || u + vv > 1) return false;
            t = Vector3.Dot(e2, q) * inv;
            return t > 0;
        }

        static string PlayerOut => Path.Combine(Application.dataPath, "../Temp/player_ground.txt");

        static string Out => Path.Combine(Application.dataPath, "../Temp/map_ground.txt");
    }
}
