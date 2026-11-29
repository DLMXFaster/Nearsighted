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

            // 从 Mod 目录下加载打包好的 Shader 资源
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

            // 注册 URP 渲染管线的回调事件
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
        }

        private void OnDestroy()
        {
            // 注销事件并释放内存
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
            if (blurMat != null) Destroy(blurMat);
            if (shaderBundle != null) shaderBundle.Unload(false);
            if (tempRT != null) tempRT.Release();
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera != targetCamera || blurMat == null) return;

            // 拦截相机原本的输出，重定向到一个临时渲染纹理上
            if (camera.targetTexture == null)
            {
                tempRT = RenderTexture.GetTemporary(camera.pixelWidth, camera.pixelHeight, 24);
                camera.targetTexture = tempRT;
            }
        }

        private void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera != targetCamera || blurMat == null) return;
            if (camera.targetTexture == null || camera.targetTexture != tempRT) return;

            // 恢复相机的默认输出
            camera.targetTexture = null;

            var mgr = NearsightedManager.Instance;
            if (mgr != null)
            {
                int width = tempRT.width;
                int height = tempRT.height;

                // 将世界坐标转换为屏幕 UV 坐标，用于 Shader 计算
                Vector2 startUV = new Vector2(mgr.PlayerScreenPos.x / width, mgr.PlayerScreenPos.y / height);
                Vector2 endUV = new Vector2(mgr.RayEndScreenPos.x / width, mgr.RayEndScreenPos.y / height);

                // 计算保护圈的屏幕半径
                float worldRadiusUV = camera.orthographic
                    ? mgr.PlayerRadiusWorld / (camera.orthographicSize * 2f)
                    : mgr.PlayerRadiusWorld / (2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Abs(camera.transform.position.z));

                // 向 Shader 传递各种参数
                blurMat.SetVector("_StartUV", startUV);
                blurMat.SetVector("_EndUV", endUV);
                blurMat.SetFloat("_PlayerRadiusUV", worldRadiusUV);
                blurMat.SetFloat("_BeamWidthUV", 0.3f);

                float currentMaxBlur = Mathf.Lerp(15.0f, 50.0f, Mathf.Clamp01(mgr.CurrentNearsightedness));
                blurMat.SetFloat("_MaxBlurRadius", currentMaxBlur);

                float globalBlur = Mathf.Clamp01((mgr.CurrentNearsightedness - 0.66f) / 0.34f);
                blurMat.SetFloat("_GlobalBlurWeight", globalBlur);

                float blackoutWeight = Mathf.Clamp01(mgr.CurrentNearsightedness - 1.0f);
                blurMat.SetFloat("_BlackoutWeight", blackoutWeight);

                // 夜视强度的参数传递
                float nightvisionWeight = Plugin.EnableNightvision.Value ? (mgr.CurrentNightvision / Mathf.Max(mgr.NightvisionMax, 0.01f)) : 0f;
                blurMat.SetFloat("_NightvisionWeight", nightvisionWeight);
            }

            // 使用 Shader 处理临时纹理后，重新画到屏幕上
            Graphics.Blit(tempRT, null as RenderTexture, blurMat);

            // 释放临时纹理
            RenderTexture.ReleaseTemporary(tempRT);
            tempRT = null;
        }
    }
}