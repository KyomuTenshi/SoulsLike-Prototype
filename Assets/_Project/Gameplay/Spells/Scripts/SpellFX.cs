using UnityEngine;

namespace SG {
    // Создание эффектов заклинаний с нужным размером. У частиц из VFXPACK_FIRE_WALLCOEUR режим масштаба Local:
    // дочерние системы частиц не учитывают масштаб родителя, и без перевода в Hierarchy уменьшалась бы только часть огня.
    public static class SpellFX
    {
        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent, float scale)
        {
            if (prefab == null)
                return null;

            GameObject fx = Object.Instantiate(prefab, position, rotation);

            foreach (ParticleSystem particleSystem in fx.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = particleSystem.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }

            if (parent != null)
                fx.transform.SetParent(parent, true);

            fx.transform.localScale = Vector3.one * scale;
            return fx;
        }
    }
}
