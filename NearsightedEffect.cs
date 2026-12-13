using UnityEngine;
using UnityEngine.Rendering;
using System.IO;

namespace Nearsighted
{
    public class NearsightedEffect : MonoBehaviour
    {
        private Material blurMat;
        private Camera targetCamera;
        private AssetBundle shaderBundle;
        private RenderTexture tempRT;

        private void Awake()
        {
            targetCamera = GetComponent<Camera>();

            string modDirectory = Path.GetDirectoryName(GetType().Assembly.Location);
            string bundlePath = Path.Combine(modDirectory, "nearsighted.shaderbundle");

            if (File.Exists(bundlePath))
            {
                shaderBundle = AssetBundle.LoadFromFile(bundlePath);
                Shader[] allShaders = shaderBundle.LoadAllAssets<Shader>();
                if (allShaders != null && allShaders.Length > 0)
                {
                    blurMat = new Material(allShaders[0]);
                }
            }

            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
        }

        private void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
            if (blurMat != null) Destroy(blurMat);
            if (shaderBundle != null) shaderBundle.Unload(false);
            if (tempRT != null) tempRT.Release();
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (!Plugin.Cfg_EnableBlurEffect) return;
            if (camera != targetCamera || blurMat == null) return;

            if (camera.targetTexture == null)
            {
                tempRT = RenderTexture.GetTemporary(camera.pixelWidth, camera.pixelHeight, 24);
                camera.targetTexture = tempRT;
            }
        }

        private void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (!Plugin.Cfg_EnableBlurEffect) return;
            if (camera != targetCamera || blurMat == null) return;
            if (camera.targetTexture == null || camera.targetTexture != tempRT) return;

            camera.targetTexture = null;

            var mgr = NearsightedManager.Instance;
            if (mgr != null)
            {
                int width = tempRT.width;
                int height = tempRT.height;

                Vector2 startUV = new Vector2(mgr.PlayerScreenPos.x / width, mgr.PlayerScreenPos.y / height);
                Vector2 endUV = new Vector2(mgr.RayEndScreenPos.x / width, mgr.RayEndScreenPos.y / height);

                float worldRadiusUV = camera.orthographic
                    ? mgr.PlayerRadiusWorld / (camera.orthographicSize * 2f)
                    : mgr.PlayerRadiusWorld / (2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Abs(camera.transform.position.z));

                blurMat.SetVector("_StartUV", startUV);
                blurMat.SetVector("_EndUV", endUV);
                blurMat.SetFloat("_PlayerRadiusUV", worldRadiusUV);
                blurMat.SetFloat("_BeamWidthUV", Plugin.Cfg_BeamWidth);

                float renderNearsightedness = Plugin.Cfg_EnableNearsighted ? mgr.CurrentNearsightedness : 0f;

                float currentMaxBlur = Mathf.Lerp(Plugin.Cfg_BlurAtZero, Plugin.Cfg_BlurAtMax, Mathf.Clamp01(renderNearsightedness));
                blurMat.SetFloat("_MaxBlurRadius", currentMaxBlur);

                float globalStart = Mathf.Clamp(Plugin.Cfg_GlobalBlurStart, 0f, 0.99f);
                float globalBlur = Mathf.Clamp01((renderNearsightedness - globalStart) / Mathf.Max(0.01f, 1f - globalStart));
                blurMat.SetFloat("_GlobalBlurWeight", globalBlur);

                float blackoutStart = Mathf.Clamp(Plugin.Cfg_BlackoutStart, 0f, 1.99f);
                float blackoutWeight = Mathf.Clamp01(renderNearsightedness - blackoutStart);
                blurMat.SetFloat("_BlackoutWeight", blackoutWeight);

                float nightvisionWeight = Plugin.Cfg_EnableNightvision
                    ? Mathf.Clamp01(mgr.CurrentNightvision / Mathf.Max(mgr.NightvisionMax, 0.01f) * Plugin.Cfg_NightvisionStrength)
                    : 0f;
                blurMat.SetFloat("_NightvisionWeight", nightvisionWeight);
            }

            Graphics.Blit(tempRT, null as RenderTexture, blurMat);

            RenderTexture.ReleaseTemporary(tempRT);
            tempRT = null;
        }
    }
}