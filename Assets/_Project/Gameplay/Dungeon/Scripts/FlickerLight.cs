using UnityEngine;

namespace SG {
    // Живой огонь: свет чуть дрожит
    public class FlickerLight : MonoBehaviour
    {
        Light lightSource;
        float baseIntensity;
        float seed;

        void Awake()
        {
            lightSource = GetComponent<Light>();
            baseIntensity = lightSource != null ? lightSource.intensity : 1f;
            seed = Random.value * 100f;
        }

        void Update()
        {
            if (lightSource != null)
                lightSource.intensity = baseIntensity * (0.85f + 0.3f * Mathf.PerlinNoise(seed, Time.time * 6f));
        }
    }
}
