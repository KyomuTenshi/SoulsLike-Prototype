using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AshenMenu
{
    /// <summary>
    /// Drives screen brightness through a URP global Volume (Color Adjustments → Post Exposure).
    /// The menu canvas renders in Screen Space - Camera, so the whole frame (UI included) is affected,
    /// the same way the brightness option works in console games.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public class BrightnessController : MonoBehaviour
    {
        public float exposureRange = 1.6f;

        Volume volume;
        ColorAdjustments colorAdjustments;
        VolumeProfile runtimeProfile;

        void Awake()
        {
            volume = GetComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            runtimeProfile.name = "Menu Brightness (runtime)";
            colorAdjustments = runtimeProfile.Add<ColorAdjustments>(false);
            colorAdjustments.postExposure.overrideState = true;
            // keep UI colours exactly as authored: no tonemapping on the menu
            var tonemapping = runtimeProfile.Add<Tonemapping>(false);
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.None;
            volume.sharedProfile = runtimeProfile;
            GameSettings.Changed += Apply;
        }

        void Start() => Apply(GameSettings.Current);

        void OnDestroy()
        {
            GameSettings.Changed -= Apply;
            if (runtimeProfile != null) Destroy(runtimeProfile);
        }

        public void Apply(GameSettings s)
        {
            if (colorAdjustments == null) return;
            // 0.5 .. 1.5 → roughly -1.6 .. +0.9 EV
            colorAdjustments.postExposure.value = Mathf.Log(Mathf.Max(0.05f, s.brightness), 2f) * exposureRange;
        }
    }
}
