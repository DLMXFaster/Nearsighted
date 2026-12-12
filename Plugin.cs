using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using System.Collections;
using CUCoreLib.Registries;
using CUCoreLib.Data;
using Unity.IO.LowLevel.Unsafe;

namespace Nearsighted
{
    [BepInPlugin("Beta_v0.7.5_Nearsighted", "Nearsighted", "0.7.5")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        //配置项
        public static ConfigEntry<bool> EnableNearsighted;
        public static ConfigEntry<bool> EnableNightvision;
        public static ConfigEntry<float> NearsightednessTimeMultiplier;
        public static ConfigEntry<float> NightvisionTimeMultiplier;
        public static ConfigEntry<float> NearsightednessGainMultiplier;
        public static ConfigEntry<float> NightvisionGainMultiplier;
        public static ConfigEntry<float> CloseRangeSet;
        public static ConfigEntry<float> MinLightLevelSet;
        public static ConfigEntry<float> GlassesBreakFallDistanceSet;
        public static ConfigEntry<float> GlassesMaxFallDistanceSet;


        public static bool Cfg_EnableNearsighted;
        public static bool Cfg_EnableNightvision;
        public static float Cfg_MyopiaTimeMult;
        public static float Cfg_MyopiaGainMult;
        public static float Cfg_NightTimeMult;
        public static float Cfg_NightGainMult;
        public static float Cfg_CloseRange;
        public static float Cfg_MinLightLevel;
        public static float Cfg_GlassesBreakFallDistance;
        public static float Cfg_GlassesMaxFallDistance;

        //需要跟随语言刷新的配置项（说明文字）
        private static ConfigEntryBase[] localizedEntries;
        private static string[] localizedEntryKeys;

        //控制台命令（切语言时要更新说明）
        private static Command nearsightedCommand;

        //补丁实例
        private static Harmony harmony;

        //贴图资源
        public static Sprite IconMyopia;
        public static Sprite IconBlindness;
        public static Sprite IconGlasses;
        public static Sprite IconAdvancedGlasses;
        public static Sprite IconNightvision;
        public static Sprite IconThinLens;
        public static Sprite IconThickLens;
        public static Sprite IconRollWood;
        public static Sprite IconGlassSword;
        public static Sprite IconGlassShard;

        private void Awake()
        {
            Log = Logger;

            //语言文件：Nearsighted <语言>.json，和 DLL 同目录；缺文件时回退中文
            ModLocale.Initialize(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));

            Log.LogInfo("[Nearsighted] " + ModLocale.Tr("log.loading"));

            //初始化配置文件（说明文字走 ModLocale，切语言时同步刷新）
            EnableNearsighted = Config.Bind("General", "EnableNearsighted", true, ModLocale.Tr("config.general.enableNearsighted.desc"));
            EnableNightvision = Config.Bind("General", "EnableNightvision", true, ModLocale.Tr("config.general.enableNightvision.desc"));

            NearsightednessTimeMultiplier = Config.Bind("Multipliers", "NearsightednessTimeMultiplier", 1.0f, ModLocale.Tr("config.multipliers.nearsightednessTime.desc"));
            NightvisionTimeMultiplier = Config.Bind("Multipliers", "NightvisionTimeMultiplier", 1.0f, ModLocale.Tr("config.multipliers.nightvisionTime.desc"));

            NearsightednessGainMultiplier = Config.Bind("Multipliers", "NearsightednessGainMultiplier", 1.0f, ModLocale.Tr("config.multipliers.nearsightednessGain.desc"));
            NightvisionGainMultiplier = Config.Bind("Multipliers", "NightvisionGainMultiplier", 1.0f, ModLocale.Tr("config.multipliers.nightvisionGain.desc"));
            CloseRangeSet = Config.Bind("CloseRange", "CloseRangeSet", 1.0f , ModLocale.Tr("config.closerange.desc"));
            MinLightLevelSet = Config.Bind("Light", "MinLightLevel", 0.15f, ModLocale.Tr("config.light.minlightlevel.desc"));
            GlassesBreakFallDistanceSet = Config.Bind("Fragile", "BreakFallDistance", 5f, ModLocale.Tr("config.fragile.breakDistance.desc"));
            GlassesMaxFallDistanceSet = Config.Bind("Fragile", "MaxFallDistance", 10f, ModLocale.Tr("config.fragile.maxDistance.desc"));

            localizedEntries = new ConfigEntryBase[]
            {
                EnableNearsighted, EnableNightvision,
                NearsightednessTimeMultiplier, NightvisionTimeMultiplier,
                NearsightednessGainMultiplier, NightvisionGainMultiplier,
                CloseRangeSet, MinLightLevelSet,
                GlassesBreakFallDistanceSet, GlassesMaxFallDistanceSet
            };
            localizedEntryKeys = new string[]
            {
                "config.general.enableNearsighted.desc", "config.general.enableNightvision.desc",
                "config.multipliers.nearsightednessTime.desc", "config.multipliers.nightvisionTime.desc",
                "config.multipliers.nearsightednessGain.desc", "config.multipliers.nightvisionGain.desc",
                "config.closerange.desc", "config.light.minlightlevel.desc",
                "config.fragile.breakDistance.desc", "config.fragile.maxDistance.desc"
            };

            ModLocale.LanguageChanged += OnLanguageChanged;
            ApplyConfigLocalization(false);

            Cfg_EnableNearsighted = EnableNearsighted.Value;
            Cfg_EnableNightvision = EnableNightvision.Value;
            Cfg_MyopiaTimeMult = NearsightednessTimeMultiplier.Value;
            Cfg_MyopiaGainMult = NearsightednessGainMultiplier.Value;
            Cfg_NightTimeMult = NightvisionTimeMultiplier.Value;
            Cfg_NightGainMult = NightvisionGainMultiplier.Value;
            Cfg_CloseRange = CloseRangeSet.Value;
            Cfg_MinLightLevel = MinLightLevelSet.Value;
            Cfg_GlassesBreakFallDistance = GlassesBreakFallDistanceSet.Value;
            Cfg_GlassesMaxFallDistance = GlassesMaxFallDistanceSet.Value;

            try
            {
                harmony = new Harmony("Beta_v0.7.5_Nearsighted");
                harmony.PatchAll(typeof(Patch_Body_Ragdoll));
                harmony.PatchAll(typeof(Patch_Utils_Create_GlassShards));
            }
            catch (Exception e) { Log.LogWarning("[Nearsighted] " + ModLocale.Fmt("log.harmonyFailed", e.Message)); }

            LoadAssets();
            RegisterItemsAndRecipes();

            StartCoroutine(ConstantCameraWatcher());
        }

        private void LoadAssets()
        {
            IconThickLens = LoadEmbeddedSprite("Images.thick_lens.png", 2, 34f);
            IconMyopia = LoadEmbeddedSprite("Images.IconMyopia.png", 1, 100f);
            IconBlindness = LoadEmbeddedSprite("Images.IconBlindness.png", 1, 100f);
            IconNightvision = LoadEmbeddedSprite("Images.IconNightvision.png", 1, 100f);
            IconGlasses = LoadEmbeddedSprite("Images.glasses.png", 4, 34f);
            IconAdvancedGlasses = LoadEmbeddedSprite("Images.advanced_glasses.png", 4, 34f);
            IconThinLens = LoadEmbeddedSprite("Images.thin_lens.png", 2, 34f);
            IconRollWood = LoadEmbeddedSprite("Images.roll_wood.png", 1, 50f);
            IconGlassSword = LoadEmbeddedSprite("Images.glass_sword.png", 3, 34f);
            IconGlassShard = LoadEmbeddedSprite("Images.glass_shard.png", 1, 100f);
        }

        private Sprite LoadEmbeddedSprite(string resourceName, int scale = 1, float ppu = 100f)
        {
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                string fullPath = "nearsighted." + resourceName;

                using (Stream stream = assembly.GetManifestResourceStream(fullPath))
                {
                    if (stream == null) return null;

                    byte[] buffer = new byte[stream.Length];
                    stream.Read(buffer, 0, buffer.Length);

                    Texture2D originalTex = new Texture2D(2, 2);
                    ImageConversion.LoadImage(originalTex, buffer);

                    int newWidth = originalTex.width * scale;
                    int newHeight = originalTex.height * scale;
                    Texture2D scaledTex = new Texture2D(newWidth, newHeight, TextureFormat.RGBA32, false);

                    scaledTex.filterMode = FilterMode.Point;
                    scaledTex.wrapMode = TextureWrapMode.Clamp;

                    for (int y = 0; y < newHeight; y++)
                    {
                        for (int x = 0; x < newWidth; x++)
                        {
                            Color pixelColor = originalTex.GetPixel(x / scale, y / scale);
                            scaledTex.SetPixel(x, y, pixelColor);
                        }
                    }
                    scaledTex.Apply();

                    return Sprite.Create(scaledTex, new Rect(0, 0, newWidth, newHeight), new Vector2(0.5f, 0.5f), ppu);
                }
            }
            catch (Exception e)
            {
                Log.LogError("[Nearsighted] " + ModLocale.Fmt("log.spriteFailed", resourceName, e.Message));
                return null;
            }
        }

        private void RegisterItemsAndRecipes()
        {
            try
            {
                ItemRegistry.Register(
                    "rollwood",
                    new CustomItemInfo
                    {
                        fullName = ModLocale.Tr("item.rollwood.name"),
                        description = ModLocale.Tr("item.rollwood.desc"),
                        category = "material",
                        WorldSpawnPerChunk = 0.02f,
                        weight = 0.0f,
                        value = 0
                    },
                    IconRollWood
                );

                ItemRegistry.Register(
                    "thin_lens",
                    new CustomItemInfo
                    {
                        fullName = ModLocale.Tr("item.thin_lens.name"),
                        description = ModLocale.Tr("item.thin_lens.desc"),
                        category = "material",
                        WorldSpawnPerChunk = 0.02f,
                        DropPool = DropPool.MedicalCrate | DropPool.Trader2,
                        weight = 0.1f,
                        value = 20
                    },
                    IconThinLens
                );

                ItemRegistry.Register(
                    "thick_lens",
                    new CustomItemInfo
                    {
                        fullName = ModLocale.Tr("item.thick_lens.name"),
                        description = ModLocale.Tr("item.thick_lens.desc"),
                        category = "material",
                        DropPool = DropPool.MedicalCrate | DropPool.Trader3,
                        weight = 0.1f,
                        value = 20
                    },
                    IconThickLens
                );

                RecipeRegistry.Register(new Recipe
                {
                    INT = 7,
                    specialKnown = true,
                    result = new RecipeResult { id = "thin_lens", amount = 1 },
                    items = new List<RecipeItem>
                    {
                        new RecipeItem { specificId = "nails", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "flexiglass", minimumCondition = 0.1f }
                    },
                    category = Recipes.RecipeCategory.Materials
                });

                RecipeRegistry.Register(new Recipe
                {
                    INT = 7,
                    specialKnown = true,
                    result = new RecipeResult { id = "thick_lens", amount = 1 },
                    items = new List<RecipeItem>
                    {
                        new RecipeItem { specificId = "nails", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "nails", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "flexiglass", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "flexiglass", minimumCondition = 0.1f }
                    },
                    category = Recipes.RecipeCategory.Materials
                });

                ItemRegistry.Register(
                    "myopia_glasses",
                    new CustomItemInfo
                    {
                        fullName = ModLocale.Tr("item.myopia_glasses.name"),
                        description = ModLocale.Tr("item.myopia_glasses.desc"),
                        category = "tool",
                        wearable = true,
                        WorldSpawnPerChunk = 0.02f,
                        SpawnFrequency = 1,
                        onlyHoldInHands = true,
                        DropPool = DropPool.AllTraders,
                        wearableCanBeHeld = true,
                        desiredWearLimb = "Head",
                        wearSlotId = "eyes",
                        WornSprite = IconGlasses,
                        weight = 0.5f,
                        value = 50
                    }.AddSpawnComponent<MyopiaGlassesScript>(),
                    IconGlasses
                );

                RecipeRegistry.Register(new Recipe
                {
                    INT = 10,
                    specialKnown = true,
                    result = new RecipeResult { id = "myopia_glasses", amount = 1 },
                    items = new List<RecipeItem>
                    {
                        new RecipeItem { specificId = "scrapcube", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "thin_lens", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "thin_lens", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "processedcopper", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "canvas", minimumCondition = 0.1f }
                    },
                    category = Recipes.RecipeCategory.Utilities
                });

                ItemRegistry.Register(
                    "advanced_myopia_glasses",
                    new CustomItemInfo
                    {
                        fullName = ModLocale.Tr("item.advanced_myopia_glasses.name"),
                        description = ModLocale.Tr("item.advanced_myopia_glasses.desc"),
                        category = "tool",
                        WorldSpawnPerChunk = 0.02f,
                        DropPool = DropPool.DropCapsule,
                        SpawnFrequency = 1,
                        onlyHoldInHands = true,
                        wearable = true,
                        wearableCanBeHeld = true,
                        desiredWearLimb = "Head",
                        wearSlotId = "eyes",
                        WornSprite = IconAdvancedGlasses,
                        weight = 0.5f,
                        value = 150
                    }.AddSpawnComponent<MyopiaGlassesScript>(),
                    IconAdvancedGlasses
                );

                RecipeRegistry.Register(new Recipe
                {
                    INT = 15,
                    specialKnown = true,
                    result = new RecipeResult { id = "advanced_myopia_glasses", amount = 1 },
                    items = new List<RecipeItem>
                    {
                        new RecipeItem { specificId = "scrapcube", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "thick_lens", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "thick_lens", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "processedcopper", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "canvas", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "titaniumsheet", minimumCondition = 0.1f }
                    },
                    category = Recipes.RecipeCategory.Utilities
                });

                ItemRegistry.Register(
                    "glass_sword",
                    new CustomItemInfo
                    {
                        fullName = ModLocale.Tr("item.glass_sword.name"),
                        description = ModLocale.Tr("item.glass_sword.desc"),
                        category = "tool",
                        WorldSpawnPerChunk = 0.01f,
                        tags = "tool,cangetwet,cutting",
                        slotRotation = -90f,
                        usable = true,
                        onlyHoldInHands = true,
                        SpawnFrequency = 1,
                        DropPool = DropPool.DropCapsule | DropPool.AllTraders,
                        usableWithLMB = true,
                        usableOnLimb = true,
                        autoAttack = true,
                        destroyAtZeroCondition = true,
                        weight = 1.5f,
                        value = 10,
                        VisualOffset = new Vector2(2f, 0f),
                        Tool = new ToolProperties
                        {
                            Damage = 3402800f,//基础伤害
                            StructuralDamage = 50f,              //挖掘方块伤害
                            Cooldown = 0.4f,                     //攻击冷却
                            AttackCooldownMultiplier = 0.2286f,  //命中方块后 cooldown * 3.5 * 该值 ≈ 0.32（挖掘冷却）
                            Distance = 7f,                     //攻击距离
                            KnockBack = 300f,                    //命中冲量
                            StaminaUse = 0.3f,                   //体力消耗
                            ConditionLossOnHit = 0.35f            //每次命中掉 35% 耐久
                        }
                    },
                    IconGlassSword
                );

                ItemRegistry.Register(
                    "glass_shard",
                    new CustomItemInfo
                    {
                        fullName = ModLocale.Tr("item.glass_shard.name"),
                        description = ModLocale.Tr("item.glass_shard.desc"),
                        category = "material",
                        tags = "material",
                        weight = 0.05f,
                        value = 2
                    },
                    IconGlassShard
                );

                RecipeRegistry.Register(new Recipe
                {
                    INT = 12,
                    specialKnown = true,
                    result = new RecipeResult { id = "glass_sword", amount = 1 },
                    items = new List<RecipeItem>
                    {
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "scrappanel", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "scrappanel", minimumCondition = 0.1f }
                    },
                    category = Recipes.RecipeCategory.Tools
                });
            }
            catch (Exception e) { Log.LogWarning("[Nearsighted] " + ModLocale.Fmt("log.registerFailed", e.Message)); }
        }

        private IEnumerator ConstantCameraWatcher()
        {
            bool consoleRegistered = false;

            while (true)
            {
                yield return new WaitForSeconds(1f);

                //主菜单里没有 NearsightedManager，也要能跟着游戏切语言
                ModLocale.Tick();

                if (!consoleRegistered && ConsoleScript.instance != null && ConsoleScript.Commands.Count > 0)
                {
                    RegisterConsoleCommands();
                    consoleRegistered = true;
                }

                if (PlayerCamera.main != null)
                {
                    Camera cam = PlayerCamera.main.GetComponent<Camera>();
                    if (cam != null)
                    {
                        if (cam.gameObject.GetComponent<NearsightedManager>() == null)
                        {
                            var effect = cam.gameObject.GetComponent<NearsightedEffect>();
                            if (effect == null) effect = cam.gameObject.AddComponent<NearsightedEffect>();

                            var manager = cam.gameObject.AddComponent<NearsightedManager>();
                            manager.Initialize(PlayerCamera.main, cam);

                            Log.LogInfo("[Nearsighted] " + ModLocale.Tr("log.cameraAttached"));
                        }
                    }
                }
            }
        }

        private void OnLanguageChanged()
        {
            ApplyConfigLocalization(true);
            ApplyConsoleLocalization();
        }

        ///<summary>切语言后同步控制台命令的说明文字。</summary>
        private static void ApplyConsoleLocalization()
        {
            Command cmd = nearsightedCommand;
            if (cmd == null) return;

            try
            {
                cmd.description = ModLocale.Tr("console.desc");
                if (cmd.argDescription != null && cmd.argDescription.Length > 1)
                    cmd.argDescription[1] = new ValueTuple<string, string>(
                        cmd.argDescription[1].Item1, ModLocale.Tr("console.argValueDesc"));
            }
            catch { }
        }

        ///<summary>往游戏控制台发一条带颜色的本地化消息。</summary>
        private static void Alert(string key, params object[] args)
        {
            LogToGameConsole("<color=green>[Nearsighted] " + ModLocale.Fmt(key, args) + "</color>");
        }

        ///<summary>把配置项说明刷成当前语言；save=true 时顺便把 .cfg 重写一遍。</summary>
        private void ApplyConfigLocalization(bool save)
        {
            if (localizedEntries == null || localizedEntryKeys == null) return;

            int count = Mathf.Min(localizedEntries.Length, localizedEntryKeys.Length);
            for (int i = 0; i < count; i++)
            {
                ConfigEntryBase entry = localizedEntries[i];
                if (entry == null) continue;

                try { SetEntryDescription(entry, ModLocale.Tr(localizedEntryKeys[i])); }
                catch (Exception e) { Log?.LogWarning("[Nearsighted] " + ModLocale.Fmt("log.configDescFailed", e.Message)); }
            }

            if (!save) return;

            try { Config.Save(); }
            catch (Exception e) { Log?.LogWarning("[Nearsighted] " + ModLocale.Fmt("log.configSaveFailed", e.Message)); }
        }

        ///<summary>BepInEx 没有公开 setter，这里按版本依次尝试几种写法。</summary>
        private static bool SetEntryDescription(ConfigEntryBase entry, string text)
        {
            if (entry == null || string.IsNullOrEmpty(text)) return false;

            var newDescription = new ConfigDescription(text);
            var entryType = typeof(ConfigEntryBase);

            var prop = entryType.GetProperty("Description", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                try { prop.SetValue(entry, newDescription); return true; } catch { }
            }

            var field = entryType.GetField("<Description>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null)
            {
                try { field.SetValue(entry, newDescription); return true; } catch { }
            }

            var current = entry.Description;
            if (current != null)
            {
                var descriptionProp = current.GetType().GetProperty("Description", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (descriptionProp != null && descriptionProp.CanWrite)
                {
                    try { descriptionProp.SetValue(current, text); return true; } catch { }
                }
            }

            return false;
        }

        private static void LogToGameConsole(string msg)
        {
            if (ConsoleScript.instance != null)
            {
                try
                {
                    MethodInfo method = typeof(ConsoleScript).GetMethod("LogToConsole", BindingFlags.NonPublic | BindingFlags.Instance);
                    method?.Invoke(ConsoleScript.instance, new object[] { msg });
                }
                catch { Log.LogWarning(msg); }
            }
            else { Log.LogInfo(msg); }
        }

        private void RegisterConsoleCommands()
        {
            try
            {
                if (ConsoleScript.SearchExact("nearsighted") != null) return;

                Dictionary<int, List<string>> autofill = new Dictionary<int, List<string>>();

                autofill.Add(0, new List<string> { "nearsightedness_prescription", "nightvision", "lightlevel", "falldmg", "trigger_daze" , "current_parameters", "lights" });

                Command cmd = new Command(
                    "nearsighted",
                    ModLocale.Tr("console.desc"),
                    delegate (string[] args)
                    {
                        if (args.Length >= 2)
                        {
                            if (args[1] == "current_parameters")
                            {
                                Alert("console.parameters",
                                    NearsightedManager.Instance.CurrentNearsightedness,
                                    NearsightedManager.Instance.CurrentNightvision,
                                    NearsightedManager.Instance.CurrentMaxRayDistance,
                                    LightProbe.LastLevel,
                                    LightProbe.LastSource ?? ModLocale.Tr("console.none"));
                            }
                            if (args[1] == "lights")
                            {
                                if (NearsightedManager.Instance != null)
                                {
                                    var lines = new List<string>();
                                    LightProbe.DescribeNearbyLights(NearsightedManager.Instance.PlayerWorldPos, 60f, 15, lines);
                                    Alert("console.lightsHeader", LightProbe.LastLevel, NearsightedManager.Instance.MinLightLevel);
                                    for (int i = 0; i < lines.Count; i++) LogToGameConsole("  " + lines[i]);
                                }
                                return;
                            }
                            if (args[1] == "trigger_daze")
                            {
                                if (NearsightedManager.Instance != null)
                                {
                                    NearsightedManager.Instance.TriggerDaze();
                                    Alert("console.dazeForced");
                                }
                                return;
                            }

                            if (args.Length >= 3 && float.TryParse(args[2], out float val))
                            {
                                if (NearsightedManager.Instance != null)
                                {
                                    if (args[1] == "nearsightedness_prescription")
                                    {
                                        NearsightedManager.Instance.SetPrescription(val);
                                        Alert("console.setNearsightedness", val);
                                    }
                                    else if (args[1] == "nightvision")
                                    {
                                        NearsightedManager.Instance.SetNightvision(val);
                                        Alert("console.setNightvision", val);
                                    }
                                    else if (args[1] == "lightlevel")
                                    {
                                        NearsightedManager.Instance.MinLightLevel = Mathf.Clamp(val, 0.01f, 2f);
                                        Plugin.Cfg_MinLightLevel = NearsightedManager.Instance.MinLightLevel;
                                        Alert("console.setLightLevel", val);
                                    }
                                    else if (args[1] == "falldmg")
                                    {
                                        NearsightedManager.Instance.SimulateFall(val);
                                        Alert("console.fallApplied", val);
                                    }
                                }
                            }
                        }
                    },
                    autofill,
                    new ValueTuple<string, string>[]
                    {
                        new ValueTuple<string, string>("string", "nearsightedness_prescription / nightvision / lightlevel / falldmg / trigger_daze / Current_parameters / lights"),
                        new ValueTuple<string, string>("float", ModLocale.Tr("console.argValueDesc"))
                    }
                );
                ConsoleScript.Commands.Add(cmd);
                nearsightedCommand = cmd;
            }
            catch (Exception e) { Log.LogWarning("[Nearsighted] " + ModLocale.Fmt("log.consoleRegisterFailed", e.Message)); }
        }
    }
}