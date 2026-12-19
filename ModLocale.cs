using System;
using System.Collections.Generic;
using System.IO;
using CUCoreLib.Data;
using CUCoreLib.Registries;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Nearsighted
{
    ///<summary>
    ///mod 自己的语言文件：放在 NearsightedMod.dll 同目录（或 Locales / Lang 子目录）的
    ///"Nearsighted &lt;语言&gt;.json"，例如 "Nearsighted zh-CN.json"。
    ///语言取自游戏当前语言；该语言的 json 不存在时回退到中文（zh-CN）。
    ///</summary>
    public static class ModLocale
    {
        public const string DefaultLanguage = "zh-CN";

        private static readonly Dictionary<string, string> builtinZh = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> fallbackZh = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> active = new Dictionary<string, string>(StringComparer.Ordinal);

        private static string modDirectory;
        private static bool initialized;
        private static float nextCheckTime;

        ///<summary>语言变化后触发（配置项描述等需要跟着刷新的地方订阅它）。</summary>
        public static event Action LanguageChanged;

        ///<summary>实际生效的语言（找不到文件时会等于 zh-CN）。</summary>
        public static string ActiveLanguage { get; private set; }

        ///<summary>游戏当前要求的语言。</summary>
        public static string RequestedLanguage { get; private set; }

        ///<summary>当前语言文件路径；使用内置文本时为 null。</summary>
        public static string LoadedFilePath { get; private set; }

        static ModLocale()
        {
            AddBuiltinDefaults();
        }

        public static void Initialize(string directory)
        {
            modDirectory = directory;
            initialized = true;
            Reload();
        }

        ///<summary>取一条本地化文本；缺失时退回中文，再退回 key 本身。</summary>
        public static string Tr(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;

            string value;
            if (active.TryGetValue(key, out value) && !string.IsNullOrEmpty(value)) return value;
            if (fallbackZh.TryGetValue(key, out value) && !string.IsNullOrEmpty(value)) return value;
            return key;
        }

        ///<summary>取一条本地化文本并格式化；语言文件写坏了也不会抛异常。</summary>
        public static string Fmt(string key, params object[] args)
        {
            string pattern = Tr(key);
            if (args == null || args.Length == 0) return pattern;

            try { return string.Format(pattern, args); }
            catch { return pattern; }
        }

        ///<summary>每秒检查一次游戏语言是否变了（游戏切语言会重载场景，但不会重载 mod）。</summary>
        public static void Tick()
        {
            if (!initialized) return;
            if (Time.unscaledTime < nextCheckTime) return;
            nextCheckTime = Time.unscaledTime + 1f;

            //每秒同步一次：CUCoreLib 注入新世界时可能重建 ItemInfo，这里兜住
            ApplyToRegisteredItems();

            string current = DetectGameLanguage();
            if (!string.Equals(current, RequestedLanguage, StringComparison.OrdinalIgnoreCase))
                Reload();
        }

        public static void Reload()
        {
            RequestedLanguage = DetectGameLanguage();

            fallbackZh.Clear();
            foreach (var pair in builtinZh) fallbackZh[pair.Key] = pair.Value;
            string zhPath = TryLoadInto(fallbackZh, DefaultLanguage);

            active.Clear();
            foreach (var pair in fallbackZh) active[pair.Key] = pair.Value;

            ActiveLanguage = DefaultLanguage;
            LoadedFilePath = zhPath;

            if (!string.Equals(RequestedLanguage, DefaultLanguage, StringComparison.OrdinalIgnoreCase))
            {
                string path = TryLoadInto(active, RequestedLanguage);
                if (path != null)
                {
                    ActiveLanguage = RequestedLanguage;
                    LoadedFilePath = path;
                    Plugin.Log?.LogInfo("[Nearsighted] " + Fmt("log.locale.loaded", path));
                }
                else
                {
                    Plugin.Log?.LogWarning("[Nearsighted] " + Fmt("log.locale.fallback", RequestedLanguage));
                }
            }
            else if (initialized)
            {
                Plugin.Log?.LogInfo("[Nearsighted] " + Fmt("log.locale.chinese", LoadedFilePath ?? Tr("log.locale.builtinTag")));
            }

            ApplyToRegisteredItems();

            var handler = LanguageChanged;
            if (handler != null)
            {
                try { handler(); }
                catch (Exception e) { Plugin.Log?.LogWarning("[Nearsighted] " + Fmt("log.locale.callbackFailed", e.Message)); }
            }
        }

        ///<summary>把当前语言的物品名/描述写回游戏注册表，切语言后无需重启也能生效。</summary>
        public static void ApplyToRegisteredItems()
        {
            var items = Item.GlobalItems;
            if (items == null) return;

            ApplyItem(items, "rollwood", "item.rollwood");
            ApplyItem(items, "thin_lens", "item.thin_lens");
            ApplyItem(items, "thick_lens", "item.thick_lens");
            ApplyItem(items, "myopia_glasses", "item.myopia_glasses");
            ApplyItem(items, "advanced_myopia_glasses", "item.advanced_myopia_glasses");
            ApplyItem(items, "glass_sword", "item.glass_sword");
            ApplyItem(items, "glass_pickaxe", "item.glass_pickaxe");
            ApplyItem(items, "glass_shard", "item.glass_shard");
        }

        public static string DetectGameLanguage()
        {
            string lang = null;

            try { lang = Locale.currentLangName; } catch { }
            if (string.IsNullOrWhiteSpace(lang))
            {
                try { lang = PlayerPrefs.GetString("locale", string.Empty); } catch { }
            }

            if (string.IsNullOrWhiteSpace(lang))
            {
                //和游戏 Locale.LoadLanguage 的默认规则保持一致
                try
                {
                    SystemLanguage sys = Application.systemLanguage;
                    lang = (sys == SystemLanguage.Chinese || sys == SystemLanguage.ChineseSimplified ||
                            sys == SystemLanguage.ChineseTraditional)
                        ? "zh-CN"
                        : "EN";
                }
                catch
                {
                    lang = DefaultLanguage;
                }
            }

            return lang.Trim();
        }

        private static void ApplyItem(Dictionary<string, ItemInfo> items, string id, string keyPrefix)
        {
            string name = Tr(keyPrefix + ".name");
            string desc = Tr(keyPrefix + ".desc");

            ItemInfo info;
            if (items.TryGetValue(id, out info) && info != null)
            {
                info.fullName = name;
                info.description = desc;
            }

            //CUCoreLib 注册表里的模板也同步一份，否则新世界注入时会用注册那一刻的语言覆盖回去
            try
            {
                CustomItemInfo custom;
                if (ItemRegistry.TryGetCustomInfo(id, out custom) && custom != null)
                {
                    custom.fullName = name;
                    custom.description = desc;
                }
            }
            catch { }
        }

        private static string TryLoadInto(Dictionary<string, string> target, string language)
        {
            string path = FindLanguageFile(language);
            if (path == null) return null;

            try
            {
                var root = JObject.Parse(File.ReadAllText(path));

                JObject section = root["strings"] as JObject;
                if (section == null) section = root;

                foreach (var property in section.Properties())
                {
                    if (string.IsNullOrWhiteSpace(property.Name)) continue;

                    string value = property.Value.Type == JTokenType.String
                        ? property.Value.Value<string>()
                        : property.Value.ToString();

                    if (!string.IsNullOrWhiteSpace(value)) target[property.Name.Trim()] = value;
                }

                return path;
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("[Nearsighted] " + Fmt("log.locale.parseFailed", path, e.Message));
                return null;
            }
        }

        private static string FindLanguageFile(string language)
        {
            if (string.IsNullOrWhiteSpace(language) || string.IsNullOrEmpty(modDirectory)) return null;

            //语言代码可能是 zh-CN 也可能是 zh_CN，两种都试
            var fileNames = new List<string> { "Nearsighted " + language + ".json" };
            if (language.IndexOf('-') >= 0)
                fileNames.Add("Nearsighted " + language.Replace('-', '_') + ".json");
            else if (language.IndexOf('_') >= 0)
                fileNames.Add("Nearsighted " + language.Replace('_', '-') + ".json");

            for (int n = 0; n < fileNames.Count; n++)
            {
                string fileName = fileNames[n];
                string[] candidates =
                {
                    Path.Combine(modDirectory, fileName),
                    Path.Combine(modDirectory, "Locales", fileName),
                    Path.Combine(modDirectory, "Lang", fileName)
                };

                for (int i = 0; i < candidates.Length; i++)
                {
                    try
                    {
                        if (File.Exists(candidates[i])) return candidates[i];
                    }
                    catch { }
                }
            }

            //大小写不敏感扫描（Linux/Proton 下文件系统区分大小写）
            try
            {
                string[] files = Directory.GetFiles(modDirectory, "Nearsighted *.json");
                for (int n = 0; n < fileNames.Count; n++)
                {
                    for (int i = 0; i < files.Length; i++)
                    {
                        if (string.Equals(Path.GetFileName(files[i]), fileNames[n], StringComparison.OrdinalIgnoreCase))
                            return files[i];
                    }
                }
            }
            catch { }

            return null;
        }

        private static void AddBuiltinDefaults()
        {
            builtinZh["item.rollwood.name"] = "滚木";
            builtinZh["item.rollwood.desc"] = "（无法显示）";
            builtinZh["item.thin_lens.name"] = "薄的镜片";
            builtinZh["item.thin_lens.desc"] = "一块经过精心打磨的玻璃透镜，用于制作光学设备。";
            builtinZh["item.thick_lens.name"] = "厚的镜片";
            builtinZh["item.thick_lens.desc"] = "一块经过精心打磨的玻璃透镜，用于制作光学设备。";
            builtinZh["item.myopia_glasses.name"] = "差一点的眼镜";
            builtinZh["item.myopia_glasses.desc"] = "一副能稍微缓解近视的眼镜。";
            builtinZh["item.advanced_myopia_glasses.name"] = "好一点的眼镜";
            builtinZh["item.advanced_myopia_glasses.desc"] = "一副能大幅缓解近视的眼镜。";
            builtinZh["item.glass_sword.name"] = "玻璃剑";
            builtinZh["item.glass_sword.desc"] = "用镜片磨成的剑。锋利得离谱，但摔一下就可能碎。";
            builtinZh["item.glass_shard.name"] = "玻璃碎片";
            builtinZh["item.glass_shard.desc"] = "锋利的玻璃碎片，可以用来制作玻璃武器。";
            builtinZh["item.glass_pickaxe.name"] = "玻璃镐";
            builtinZh["item.glass_pickaxe.desc"] = "用玻璃碎片磨成的镐。挖得很快很狠，但也很脆。";

            builtinZh["moodle.myopia.1.name"] = "轻度近视";
            builtinZh["moodle.myopia.1.desc"] = "远处的事物有些模糊。({0}%)";
            builtinZh["moodle.myopia.2.name"] = "中度近视";
            builtinZh["moodle.myopia.2.desc"] = "视野边缘的清晰度在下降。({0}%)";
            builtinZh["moodle.myopia.3.name"] = "重度近视";
            builtinZh["moodle.myopia.3.desc"] = "不戴眼镜几乎看不清路了。({0}%)";
            builtinZh["moodle.blind.1.name"] = "轻度失明";
            builtinZh["moodle.blind.1.desc"] = "视野正在收缩。({0}%)";
            builtinZh["moodle.blind.2.name"] = "中度失明";
            builtinZh["moodle.blind.2.desc"] = "世界只剩模糊的光晕。({0}%)";
            builtinZh["moodle.blind.3.name"] = "重度失明";
            builtinZh["moodle.blind.3.desc"] = "你什么都看不见了。({0}%)";
            builtinZh["moodle.nightvision.name"] = "夜视";
            builtinZh["moodle.nightvision.desc"] = "你的眼睛逐渐适应了黑暗。({0}%)";

            builtinZh["fragile.fall.damaged"] = "{0} 从约 {1} 格高处摔落，耐久只剩 {2}%。";
            builtinZh["fragile.fall.broken"] = "{0} 从约 {1} 格高处摔落，碎了！";
            builtinZh["fragile.fall.none"] = "从约 {0} 格高处摔落（身上没有眼镜或镜片）。";

            builtinZh["config.general.enableNearsighted.desc"] = "是否启用近视系统";
            builtinZh["config.general.enableNightvision.desc"] = "是否启用夜视系统";
            builtinZh["config.multipliers.nearsightednessTime.desc"] = "近视累积时间倍率（越小越快，正常300秒 * 倍率）";
            builtinZh["config.multipliers.nightvisionTime.desc"] = "夜视累积时间倍率（越小越快，正常120秒 * 倍率）";
            builtinZh["config.multipliers.nearsightednessGain.desc"] = "近视增长倍率";
            builtinZh["config.multipliers.nightvisionGain.desc"] = "夜视增长倍率";
            builtinZh["config.closerange.desc"] = "近视判断范围（越小越短，正常10 * 倍率）";
            builtinZh["config.light.minlightlevel.desc"] = "光照判定阈值：光源打到玩家身上的强度总和达到该值才算“在光里”。游戏环境光强度是 0 / 0.12 / 0.4 / 0.7；调低更容易判为黑暗（夜视更容易涨）。";
            builtinZh["config.fragile.breakDistance.desc"] = "摔落多少格后开始损坏眼镜／镜片（默认 10 格，从 1% 开始按曲线增长）";
            builtinZh["config.fragile.maxDistance.desc"] = "摔到多少格时完全摔碎（默认 20 格）";
            builtinZh["config.compat.multiplayer.desc"] = "启用联机兼容：通过 CUCoreLib 的 MultiplayerApi 获取本地玩家身体、同步配置";
            builtinZh["config.compat.syncConfig.desc"] = "联机时同步配置（以主机为准）";
            builtinZh["config.compat.hostOnlyShards.desc"] = "联机时只有主机生成玻璃碎片，避免各客户端重复生成";
            builtinZh["config.compat.localBody.desc"] = "联机时优先使用 MultiplayerApi 解析出的本地玩家身体";
            builtinZh["config.compat.hostOnlyWorldItems.desc"] = "联机时只有主机结算世界物品（丢出去的眼镜等）的摔落耐久，避免各端不一致";
            builtinZh["config.effects.enable.desc"] = "是否启用近视模糊后期效果";
            builtinZh["config.effects.blurZero.desc"] = "近视 0 时的最大模糊半径";
            builtinZh["config.effects.blurMax.desc"] = "近视 1.0 时的最大模糊半径";
            builtinZh["config.effects.globalStart.desc"] = "全屏模糊开始出现的近视度";
            builtinZh["config.effects.blackoutStart.desc"] = "开始黑屏（失明）的近视度";
            builtinZh["config.effects.beamWidth.desc"] = "清晰视野光柱的宽度（UV 单位）";
            builtinZh["config.effects.nightvision.desc"] = "夜视效果的强度倍率";
            builtinZh["config.effects.clearRadius.desc"] = "玩家周围清晰圆的半径（世界单位）";
            builtinZh["config.ui.toggleKey.desc"] = "打开/关闭设置界面的按键（默认 F1）";
            builtinZh["config.update.check.desc"] = "启动后检查 GitHub Releases 是否有新版本（只在游戏内控制台和日志中提示，不会自动更新）";
            builtinZh["console.loaded"] = "[Nearsighted] v{0} 已加载。";
            builtinZh["console.updateAvailable"] = "[Nearsighted] 需要更新：{0}（当前 {1}）";
            builtinZh["console.updateLatest"] = "[Nearsighted] 已是最新版本。";
            builtinZh["console.updateFailed"] = "[Nearsighted] 检查更新失败。";
            builtinZh["console.updateNoRelease"] = "[Nearsighted] 暂无可更新的版本。";
            builtinZh["ui.title"] = "Nearsighted 设置";
            builtinZh["ui.hint"] = "按 {0} 打开/关闭；改动立即生效。";
            builtinZh["ui.section.general"] = "常规";
            builtinZh["ui.section.multipliers"] = "倍率";
            builtinZh["ui.section.detection"] = "视野与光照判定";
            builtinZh["ui.section.fragile"] = "易碎物品";
            builtinZh["ui.section.compatibility"] = "联机兼容";
            builtinZh["ui.section.effects"] = "画面效果";
            builtinZh["ui.section.keybind"] = "快捷键";
            builtinZh["ui.on"] = "开";
            builtinZh["ui.off"] = "关";
            builtinZh["ui.pressKey"] = "按下按键…";
            builtinZh["ui.reset"] = "重置为默认";
            builtinZh["ui.label.EnableNearsighted"] = "启用近视系统";
            builtinZh["ui.label.EnableNightvision"] = "启用夜视系统";
            builtinZh["ui.label.NearsightednessTimeMultiplier"] = "近视累积时间倍率";
            builtinZh["ui.label.NightvisionTimeMultiplier"] = "夜视累积时间倍率";
            builtinZh["ui.label.NearsightednessGainMultiplier"] = "近视增长倍率";
            builtinZh["ui.label.NightvisionGainMultiplier"] = "夜视增长倍率";
            builtinZh["ui.label.CloseRangeSet"] = "近距离判定范围倍率";
            builtinZh["ui.label.MinLightLevel"] = "光照阈值";
            builtinZh["ui.label.BreakFallDistance"] = "易碎起始高度（格）";
            builtinZh["ui.label.MaxFallDistance"] = "摔碎高度（格）";
            builtinZh["ui.label.MultiplayerSupport"] = "启用联机兼容";
            builtinZh["ui.label.SyncConfigInMultiplayer"] = "联机时同步配置";
            builtinZh["ui.label.HostOnlyShards"] = "仅主机生成玻璃碎片";
            builtinZh["ui.label.PreferLocalPlayerBody"] = "使用本地玩家身体";
            builtinZh["ui.label.HostOnlyWorldItemDamage"] = "仅主机结算世界物品耐久";
            builtinZh["ui.label.EnableBlurEffect"] = "启用近视模糊效果";
            builtinZh["ui.label.BlurAtZero"] = "模糊半径（近视 0）";
            builtinZh["ui.label.BlurAtMax"] = "模糊半径（近视 1.0）";
            builtinZh["ui.label.GlobalBlurStart"] = "全屏模糊起始近视度";
            builtinZh["ui.label.BlackoutStart"] = "黑屏起始近视度";
            builtinZh["ui.label.BeamWidth"] = "清晰视野光柱宽度";
            builtinZh["ui.label.NightvisionStrength"] = "夜视效果强度";
            builtinZh["ui.label.ClearRadius"] = "清晰圆半径";
            builtinZh["ui.label.ToggleKey"] = "打开设置界面的按键";

            builtinZh["log.loading"] = "Nearsighted 载入中… (v1.0.0)";
            builtinZh["log.locale.loaded"] = "已加载语言文件: {0}";
            builtinZh["log.locale.fallback"] = "找不到 \"Nearsighted {0}.json\"，已回退到中文。";
            builtinZh["log.locale.chinese"] = "使用中文文本（{0}）。";
            builtinZh["log.locale.builtinTag"] = "内置";
            builtinZh["log.locale.parseFailed"] = "解析语言文件失败 {0}: {1}";
            builtinZh["log.locale.callbackFailed"] = "语言变化回调出错: {0}";
            builtinZh["log.spriteFailed"] = "加载图片 {0} 失败: {1}";
            builtinZh["log.registerFailed"] = "注册失败: {0}";
            builtinZh["log.cameraAttached"] = "监测到新相机，已成功重新挂载组件";
            builtinZh["log.configDescFailed"] = "更新配置项说明失败: {0}";
            builtinZh["log.configSaveFailed"] = "保存配置失败: {0}";
            builtinZh["log.consoleRegisterFailed"] = "控制台注册失败: {0}";
            builtinZh["log.harmonyFailed"] = "注册补丁失败: {0}（易碎机制将只在落地时按旧逻辑判断）";
            builtinZh["log.dazeTriggered"] = "触发了恍惚症状，持续时间 {0:F1} 秒。";
            builtinZh["log.dazeRagdollFailed"] = "触发布娃娃失败: {0}";
            builtinZh["log.lightLine"] = "{0} | {1} | 强度={2:F2} | 半径={3:F1} | 距离={4:F1} | 贡献={5:F3}";
            builtinZh["log.lightSource"] = "{0}({1}, 强度={2:F2}, 半径={3:F1}, 贡献={4:F2})";
            builtinZh["log.cannotWear"] = "{0} 无法穿戴在眼镜上。";
            builtinZh["log.moodle.myopia"] = "近视度 = {0:F2}，已进入{1}。";
            builtinZh["log.moodle.none"] = "近视度 = {0:F2}，视力恢复正常。";
            builtinZh["log.moodle.nightvision"] = "夜视度 = {0:F2}，夜视生效。";
            builtinZh["log.moodle.nightvisionOff"] = "夜视度 = {0:F2}，夜视结束。";
            builtinZh["log.glasses.on"] = "戴上{0}，近视矫正 +{1:F1}。";
            builtinZh["log.glasses.off"] = "摘下{0}，近视矫正失效。";
            builtinZh["log.shardSpawnFailed"] = "生成玻璃碎片失败: {0}";
            builtinZh["log.mpSyncRegistered"] = "已注册联机配置同步。";
            builtinZh["log.mpSyncFailed"] = "注册联机配置同步失败: {0}";
            builtinZh["log.mpSyncApplied"] = "已应用主机的联机配置。";
            builtinZh["log.configMigrated"] = "已从旧配置迁移设置: {0}";
            builtinZh["log.configMigrateFailed"] = "迁移旧配置失败: {0}";

            builtinZh["console.desc"] = "控制近视或夜视参数。";
            builtinZh["console.parameters"] = "目前参数：\n近视度: {0}\n夜视度: {1}\n清晰最大距离: {2}\n光照水平: {3}\n主要光源: {4}";
            builtinZh["console.none"] = "无";
            builtinZh["console.lightsHeader"] = "光照水平 {0:F2}，阈值 {1:F2}：";
            builtinZh["console.dazeForced"] = "已强制触发恍惚状态。";
            builtinZh["console.setNearsightedness"] = "近视度已设为: {0:F2}";
            builtinZh["console.setNightvision"] = "夜视值已设为: {0:F2}";
            builtinZh["console.setLightLevel"] = "光照阈值已设为: {0:F2}";
            builtinZh["console.fallApplied"] = "已按 {0:F1} 格高度结算一次易碎物品。";
            builtinZh["console.argValueDesc"] = "0.0 到 2.0";
        }
    }
}
