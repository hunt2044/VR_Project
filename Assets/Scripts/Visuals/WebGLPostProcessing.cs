#if UNITY_WEBGL && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bai25.Visuals
{
    internal static class WebGLPostProcessing
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void ConfigureUpscaling()
        {
            if (FSRUtils.IsSupported()) return;

            // URP 17.6 constructs the EASU material even when it selects linear
            // scaling. WebGL 2 lacks the texture gathers required by EASU.
            ConfigureRenderers(GraphicsSettings.defaultRenderPipeline);
            for (int i = 0; i < QualitySettings.names.Length; i++)
                ConfigureRenderers(QualitySettings.GetRenderPipelineAssetAt(i));
        }

        private static void ConfigureRenderers(RenderPipelineAsset pipeline)
        {
            if (pipeline is not UniversalRenderPipelineAsset urp) return;
            foreach (var renderer in urp.rendererDataList)
            {
                if (renderer is not UniversalRendererData data || data.postProcessData == null) continue;
                var shaders = data.postProcessData.shaders;
                // The pass is never scheduled on this device. Reuse URP's compatible
                // scaling material input in the player, leaving package assets intact.
                if (shaders?.easuPS != null && !shaders.easuPS.isSupported &&
                    shaders.scalingSetupPS != null && shaders.scalingSetupPS.isSupported)
                    shaders.easuPS = shaders.scalingSetupPS;
            }
        }
    }
}
#endif
