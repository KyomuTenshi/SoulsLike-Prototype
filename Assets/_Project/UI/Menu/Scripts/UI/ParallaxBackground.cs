using System;
using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>
    /// Layered ink-wash backdrop: each layer drifts with the pointer / right stick by its depth,
    /// fog bands scroll slowly, light shafts breathe and the whole scene performs a very slow push-in.
    /// </summary>
    public class ParallaxBackground : MonoBehaviour
    {
        [Serializable]
        public class Layer
        {
            public RectTransform rect;
            [Range(0f, 1f)] public float depth = 0.5f;
            [HideInInspector] public Vector2 home;
        }

        [Serializable]
        public class FogBand
        {
            public RawImage image;
            public float speed = 0.004f;
            public float bobAmplitude = 6f;
            public float bobPeriod = 14f;
            [HideInInspector] public Vector2 home;
        }

        public Layer[] layers;
        public FogBand[] fog;
        public Graphic lightShafts;
        public RawImage grain;
        public RectTransform zoomRoot;
        public float maxOffset = 34f;
        public float smoothing = 2.4f;
        public float idleDrift = 0.25f;
        public float zoomAmplitude = 0.012f;
        public float zoomPeriod = 40f;

        Vector2 current;
        float shaftsBaseAlpha = 1f;
        float time;

        void Awake()
        {
            if (layers != null) foreach (var l in layers) if (l.rect != null) l.home = l.rect.anchoredPosition;
            if (fog != null) foreach (var f in fog) if (f.image != null) f.home = f.image.rectTransform.anchoredPosition;
            if (lightShafts != null) shaftsBaseAlpha = lightShafts.color.a;
        }

        void Update()
        {
            MenuInput.Tick();
            float dt = Time.unscaledDeltaTime;
            time += dt;

            Vector2 idle = new Vector2(Mathf.Sin(time * 0.11f), Mathf.Sin(time * 0.077f + 1.3f)) * idleDrift;
            Vector2 target = MenuInput.LookOffset * 0.75f + idle;
            current = Vector2.Lerp(current, target, 1f - Mathf.Exp(-smoothing * dt));

            if (layers != null)
                foreach (var l in layers)
                    if (l.rect != null) l.rect.anchoredPosition = l.home - current * (maxOffset * l.depth);

            if (fog != null)
                foreach (var f in fog)
                {
                    if (f.image == null) continue;
                    var uv = f.image.uvRect;
                    uv.x = Mathf.Repeat(uv.x + f.speed * dt, 1f);
                    f.image.uvRect = uv;
                    float bob = Mathf.Sin(time * Mathf.PI * 2f / Mathf.Max(1f, f.bobPeriod)) * f.bobAmplitude;
                    f.image.rectTransform.anchoredPosition = f.home + new Vector2(0f, bob) - current * (maxOffset * 0.6f);
                }

            if (lightShafts != null)
            {
                var c = lightShafts.color;
                c.a = shaftsBaseAlpha * (0.72f + 0.28f * Mathf.Sin(time * 0.35f));
                lightShafts.color = c;
            }

            if (grain != null)
            {
                // jitter the grain every few frames so it reads as film / paper noise rather than a static texture
                if (Time.frameCount % 3 == 0)
                {
                    var uv = grain.uvRect;
                    uv.x = UnityEngine.Random.value; uv.y = UnityEngine.Random.value;
                    grain.uvRect = uv;
                }
            }

            if (zoomRoot != null)
            {
                float z = 1f + zoomAmplitude * (0.5f + 0.5f * Mathf.Sin(time * Mathf.PI * 2f / zoomPeriod - Mathf.PI / 2f));
                zoomRoot.localScale = new Vector3(z, z, 1f);
            }
        }
    }
}
