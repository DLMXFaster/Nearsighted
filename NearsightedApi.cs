using System;
using CUCoreLib.Helpers;
using UnityEngine;

namespace Nearsighted
{
    ///<summary>供其他模组调用的公共接口，说明见 Nearsighted API.md。</summary>
    public static class NearsightedApi
    {
        public const string Version = "1.0.0";

        public const string ThinLensId = "thin_lens";
        public const string ThickLensId = "thick_lens";
        public const string MyopiaGlassesId = "myopia_glasses";
        public const string AdvancedMyopiaGlassesId = "advanced_myopia_glasses";
        public const string GlassSwordId = "glass_sword";
        public const string GlassPickaxeId = "glass_pickaxe";
        public const string GlassShardId = "glass_shard";

        ///<summary>近视阶段变化（身体, 当前近视值, 阶段）。阶段 0=正常，1-3=轻/中/重度近视，4-6=轻/中/重度失明。</summary>
        public static event Action<Body, float, int> MyopiaStageChanged;

        ///<summary>夜视效果开/关变化（身体, 当前夜视值）。</summary>
        public static event Action<Body, float> NightVisionStateChanged;

        ///<summary>设置界面打开或关闭。</summary>
        public static event Action<bool> UiVisibilityChanged;

        public static bool MyopiaEnabled { get { return Plugin.Cfg_EnableNearsighted; } }
        public static bool NightVisionEnabled { get { return Plugin.Cfg_EnableNightvision; } }
        public static bool IsUiOpen { get { return NearsightedUI.Visible; } }
        public static float MyopiaTimeMultiplier { get { return Plugin.Cfg_MyopiaTimeMult; } }
        public static float NightVisionTimeMultiplier { get { return Plugin.Cfg_NightTimeMult; } }
        public static float MyopiaGainMultiplier { get { return Plugin.Cfg_MyopiaGainMult; } }
        public static float NightVisionGainMultiplier { get { return Plugin.Cfg_NightGainMult; } }
        public static float CloseRangeMultiplier { get { return Plugin.Cfg_CloseRange; } }
        public static float MinLightLevel { get { return Plugin.Cfg_MinLightLevel; } }
        public static float GlassesBonus { get { return NearsightedManager.Instance != null ? NearsightedManager.Instance.GlassesBonus : 0f; } }
        public static float CurrentLightLevel { get { return LightProbe.LastLevel; } }
        public static string CurrentLightSource { get { return LightProbe.LastSource; } }

        ///<summary>读取身体当前的近视度（0 - 2）。</summary>
        public static float GetMyopia(Body body)
        {
            if (body == null) return 0f;
            try { return body.GetStatus<NearsightedStatus>().Value; } catch { return 0f; }
        }

        ///<summary>读取身体扣掉眼镜矫正后的有效近视度（0 - 2）。</summary>
        public static float GetEffectiveMyopia(Body body)
        {
            float value = GetMyopia(body);
            var manager = NearsightedManager.Instance;
            if (manager != null && manager.IsLocalBody(body)) value -= manager.GlassesBonus;
            return Mathf.Clamp(value, 0f, 2f);
        }

        ///<summary>设置近视度，自动限制在 0 - 2。</summary>
        public static void SetMyopia(Body body, float value)
        {
            if (body == null) return;
            try { body.GetStatus<NearsightedStatus>().Value = Mathf.Clamp(value, 0f, 2f); } catch { }
        }

        ///<summary>读取身体当前的夜视度（0 - 2）。</summary>
        public static float GetNightVision(Body body)
        {
            if (body == null) return 0f;
            try { return body.GetStatus<NightvisionStatus>().Value; } catch { return 0f; }
        }

        ///<summary>设置夜视度，自动限制在 0 - 2。</summary>
        public static void SetNightVision(Body body, float value)
        {
            if (body == null) return;
            float max = NearsightedManager.Instance != null ? NearsightedManager.Instance.NightvisionMax : 2f;
            try { body.GetStatus<NightvisionStatus>().Value = Mathf.Clamp(value, 0f, max); } catch { }
        }

        ///<summary>该身体是否是本地玩家（联机时由 CUCoreLib 解析）。</summary>
        public static bool IsLocalBody(Body body)
        {
            var manager = NearsightedManager.Instance;
            return body != null && manager != null && manager.IsLocalBody(body);
        }

        ///<summary>打开设置界面（等同按 F1）。</summary>
        public static void OpenUi() { SetUi(true); }

        ///<summary>关闭设置界面。</summary>
        public static void CloseUi() { SetUi(false); }

        ///<summary>切换设置界面。</summary>
        public static void ToggleUi() { SetUi(!NearsightedUI.Visible); }

        private static void SetUi(bool open)
        {
            PlayerCamera camera = PlayerCamera.main;
            if (camera == null) return;

            NearsightedUI ui = camera.GetComponent<NearsightedUI>();
            if (ui != null) ui.SetVisible(open);
        }

        ///<summary>物品是否启用了易碎机制。</summary>
        public static bool IsFragileItem(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && NearsightedManager.FragileItems.ContainsKey(itemId);
        }

        ///<summary>为自定义物品注册易碎机制。fragility 越大越容易摔坏，内置高级眼镜为 0.75、玻璃剑 0.25。</summary>
        public static bool RegisterFragileItem(string itemId, float fragility)
        {
            if (string.IsNullOrEmpty(itemId) || fragility <= 0f) return false;
            NearsightedManager.FragileItems[itemId] = fragility;
            return true;
        }

        ///<summary>取消物品的易碎机制。</summary>
        public static bool UnregisterFragileItem(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && NearsightedManager.FragileItems.Remove(itemId);
        }

        ///<summary>在指定位置生成玻璃碎片（联机时由主机生成并同步）。</summary>
        public static void SpawnGlassShards(Vector2 position, int count)
        {
            int amount = Mathf.Max(1, count);
            NearsightedManager.SpawnGlassShards(position, amount, amount);
        }

        ///<summary>把所有配置恢复为默认值（等同设置界面的重置按钮）。</summary>
        public static void ResetConfig()
        {
            Plugin.ResetConfigToDefaults();
        }

        internal static void RaiseMyopiaStageChanged(Body body, float value, int stage)
        {
            try { MyopiaStageChanged?.Invoke(body, value, stage); } catch { }
        }

        internal static void RaiseNightVisionStateChanged(Body body, float value)
        {
            try { NightVisionStateChanged?.Invoke(body, value); } catch { }
        }

        internal static void RaiseUiVisibilityChanged(bool visible)
        {
            try { UiVisibilityChanged?.Invoke(visible); } catch { }
        }
    }
}
