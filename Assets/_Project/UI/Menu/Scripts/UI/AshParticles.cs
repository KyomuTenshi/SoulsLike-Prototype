using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>Slow falling ash / snow drawn with UI images (no particle system needed on a UI canvas).</summary>
    [RequireComponent(typeof(RectTransform))]
    public class AshParticles : MonoBehaviour
    {
        public Sprite[] sprites;
        public int count = 46;
        public Vector2 sizeRange = new Vector2(4f, 13f);
        public Vector2 fallSpeed = new Vector2(14f, 42f);
        public float wind = -18f;
        public Color color = new Color(0.95f, 0.94f, 0.9f, 0.75f);
        public bool tintDark;

        class Flake
        {
            public RectTransform rt;
            public Image img;
            public float speed, sway, phase, spin, alpha, size;
        }

        readonly List<Flake> flakes = new List<Flake>();
        RectTransform area;

        void Start()
        {
            area = (RectTransform)transform;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Flake", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var f = new Flake { rt = (RectTransform)go.transform, img = go.GetComponent<Image>() };
                f.img.raycastTarget = false;
                if (sprites != null && sprites.Length > 0) f.img.sprite = sprites[i % sprites.Length];
                Respawn(f, true);
                flakes.Add(f);
            }
        }

        void Respawn(Flake f, bool anywhere)
        {
            Rect r = area.rect;
            f.size = Random.Range(sizeRange.x, sizeRange.y);
            float depth = Mathf.InverseLerp(sizeRange.x, sizeRange.y, f.size);
            f.speed = Mathf.Lerp(fallSpeed.x, fallSpeed.y, depth) * Random.Range(0.85f, 1.15f);
            f.sway = Random.Range(8f, 26f);
            f.phase = Random.Range(0f, 10f);
            f.spin = Random.Range(-40f, 40f);
            f.alpha = color.a * Mathf.Lerp(0.35f, 1f, depth);
            f.rt.sizeDelta = new Vector2(f.size, f.size * Random.Range(0.7f, 1f));
            float x = Random.Range(r.xMin, r.xMax + 200f);
            float y = anywhere ? Random.Range(r.yMin, r.yMax) : r.yMax + f.size * 2f;
            f.rt.anchoredPosition = new Vector2(x, y);
            var c = color; c.a = f.alpha; f.img.color = c;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            Rect r = area.rect;
            foreach (var f in flakes)
            {
                var p = f.rt.anchoredPosition;
                p.y -= f.speed * dt;
                p.x += (wind + Mathf.Sin(t * 0.6f + f.phase) * f.sway) * dt;
                f.rt.anchoredPosition = p;
                f.rt.localEulerAngles = new Vector3(0f, 0f, f.rt.localEulerAngles.z + f.spin * dt);
                if (p.y < r.yMin - 20f || p.x < r.xMin - 40f) Respawn(f, false);
            }
        }
    }
}
