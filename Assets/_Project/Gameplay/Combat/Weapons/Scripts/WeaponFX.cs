using UnityEngine;

namespace SG {
    // Шлейф за клинком во время удара. Висит на модели оружия.
    public class WeaponFX : MonoBehaviour
    {
        [Header("Weapon FX")]
        public ParticleSystem normalWeaponTrail;
        //fire weapon trail
        //dark weapon trail
        //lightning weapon trail

        // EP131: у огненного бафа свой шлейф. В туториале — отдельная система частиц; здесь тот же шлейф перекрашивается
        Color defaultTrailColor;
        bool defaultTrailColorSaved;

        public void SetTrailColor(Color? color)
        {
            if (normalWeaponTrail == null)
                return;

            ParticleSystem.MainModule main = normalWeaponTrail.main;

            if (!defaultTrailColorSaved)
            {
                defaultTrailColor = main.startColor.color;
                defaultTrailColorSaved = true;
            }

            main.startColor = color ?? defaultTrailColor;
        }

        public void PlayWeaponFX()
        {
            if (normalWeaponTrail == null)
                return;

            normalWeaponTrail.Stop();

            if (normalWeaponTrail.isStopped)
            {
                normalWeaponTrail.Play();
            }
        }

        // В туториале шлейф проигрывается фиксированное время от начала атаки. Здесь он идёт, пока открыт
        // коллайдер урона (сам взмах), и гаснет, когда тот закрывается: новые частицы не появляются, старые тают.
        public void StopWeaponFX()
        {
            if (normalWeaponTrail == null)
                return;

            normalWeaponTrail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
