using UnityEngine;
using UnityEngine.Rendering;
#if WSTO_URP
using UnityEngine.Rendering.Universal;
#endif

namespace WSTO
{
    /// <summary>Mobile quality presets (Low / Medium / High) with an automatic pick based on the device.</summary>
    public static class QualityManager
    {
        public static int Current { get; private set; } = 1;
        public static bool ShadowsEnabled => Current >= 1;

        /// <summary>-1 = auto.</summary>
        public static void Apply(int preset)
        {
            if (preset < 0) preset = AutoPreset();
            Current = Mathf.Clamp(preset, 0, 2);

            Application.targetFrameRate = Current == 0 ? 30 : 60;
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadowDistance = Current == 2 ? 45f : 28f;
            QualitySettings.shadows = Current == 0 ? ShadowQuality.Disable : ShadowQuality.HardOnly;
            QualitySettings.lodBias = Current == 0 ? 0.6f : (Current == 1 ? 1f : 1.5f);
            QualitySettings.pixelLightCount = Current == 2 ? 2 : 1;
            QualitySettings.globalTextureMipmapLimit = Current == 0 ? 1 : 0;
            Physics.defaultSolverIterations = Current == 0 ? 4 : 6;
            Time.fixedDeltaTime = Current == 0 ? 1f / 40f : 1f / 50f;

#if WSTO_URP
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = Current == 0 ? 0.75f : (Current == 1 ? 0.9f : 1f);
                urp.shadowDistance = Current == 2 ? 45f : 28f;
                urp.msaaSampleCount = Current == 2 ? 2 : 1;
                urp.supportsHDR = false;
            }
#endif
            foreach (var l in Object.FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) l.shadows = ShadowsEnabled ? LightShadows.Soft : LightShadows.None;
        }

        static int AutoPreset()
        {
            int mem = SystemInfo.systemMemorySize;
            int cores = SystemInfo.processorCount;
            if (mem > 0 && mem < 3000 || cores <= 4) return 0;
            if (mem >= 6000 && cores >= 8) return 2;
            return 1;
        }
    }
}
