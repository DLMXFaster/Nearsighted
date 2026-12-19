using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using System.Collections;
using CUCoreLib.Registries;
using CUCoreLib.Data;
using CUCoreLib.Networking;
using Newtonsoft.Json.Linq;
using Unity.IO.LowLevel.Unsafe;

namespace Nearsighted
{
    [BepInPlugin("NearsightedMod", "Nearsighted", "1.0.0")]
    [BepInDependency("net.cucorelib", "1.2")]
    [BepInDependency("CasualtiesMP", BepInDependency.DependencyFlags.SoftDependency)]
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

        //联机兼容
        public static ConfigEntry<bool> MultiplayerSupportSet;
        public static ConfigEntry<bool> SyncConfigSet;
        public static ConfigEntry<bool> HostOnlyShardsSet;
        public static ConfigEntry<bool> PreferLocalBodySet;
        public static ConfigEntry<bool> HostOnlyWorldItemsSet;

        //后期效果
        public static ConfigEntry<bool> EnableBlurEffectSet;
        public static ConfigEntry<float> BlurAtZeroSet;
        public static ConfigEntry<float> BlurAtMaxSet;
        public static ConfigEntry<float> GlobalBlurStartSet;
        public static ConfigEntry<float> BlackoutStartSet;
        public static ConfigEntry<float> BeamWidthSet;
        public static ConfigEntry<float> NightvisionStrengthSet;
        public static ConfigEntry<float> ClearRadiusSet;

        //UI
        public static ConfigEntry<KeyboardShortcut> UiToggleKey;

        //更新检查
        public static ConfigEntry<bool> CheckUpdatesSet;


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

        //联机兼容
        public static bool Cfg_MultiplayerSupport;
        public static bool Cfg_SyncConfig;
        public static bool Cfg_HostOnlyShards;
        public static bool Cfg_PreferLocalBody;
        public static bool Cfg_HostOnlyWorldItems;

        //后期效果
        public static bool Cfg_EnableBlurEffect;
        public static float Cfg_BlurAtZero;
        public static float Cfg_BlurAtMax;
        public static float Cfg_GlobalBlurStart;
        public static float Cfg_BlackoutStart;
        public static float Cfg_BeamWidth;
        public static float Cfg_NightvisionStrength;
        public static float Cfg_ClearRadius;

        //需要跟随语言刷新的配置项（说明文字）
        private static ConfigEntryBase[] localizedEntries;
        private static string[] localizedEntryKeys;

        //控制台命令（切语言时要更新说明）
        private static Command nearsightedCommand;
        private static ConsoleScript loggedConsole;

        //补丁实例
        private static Harmony harmony;
        private static Plugin instance;

        //联机配置同步
        private static bool multiplayerSyncPending;
        private static bool multiplayerSyncRegistered;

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
        public static Sprite IconGlassPickaxe;

        private void Awake()
        {
            instance = this;
            Log = Logger;

            //语言文件：Nearsighted <语言>.json，和 DLL 同目录；缺文件时回退中文
            ModLocale.Initialize(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));

            Log.LogInfo("[Nearsighted] " + ModLocale.Tr("log.loading"));

            //新配置文件是否已存在（不存在时尝试从旧版本迁移）
            bool newConfigExisted = false;
            try { newConfigExisted = File.Exists(Config.ConfigFilePath); } catch { }

            //初始化配置文件（说明文字走 ModLocale，切语言时同步刷新）
            EnableNearsighted = Config.Bind("General", "EnableNearsighted", true, ModLocale.Tr("config.general.enableNearsighted.desc"));
            EnableNightvision = Config.Bind("General", "EnableNightvision", true, ModLocale.Tr("config.general.enableNightvision.desc"));

            NearsightednessTimeMultiplier = Config.Bind("Multipliers", "NearsightednessTimeMultiplier", 1.0f, ModLocale.Tr("config.multipliers.nearsightednessTime.desc"));
            NightvisionTimeMultiplier = Config.Bind("Multipliers", "NightvisionTimeMultiplier", 1.0f, ModLocale.Tr("config.multipliers.nightvisionTime.desc"));

            NearsightednessGainMultiplier = Config.Bind("Multipliers", "NearsightednessGainMultiplier", 1.0f, ModLocale.Tr("config.multipliers.nearsightednessGain.desc"));
            NightvisionGainMultiplier = Config.Bind("Multipliers", "NightvisionGainMultiplier", 1.0f, ModLocale.Tr("config.multipliers.nightvisionGain.desc"));
            CloseRangeSet = Config.Bind("CloseRange", "CloseRangeSet", 1.0f , ModLocale.Tr("config.closerange.desc"));
            MinLightLevelSet = Config.Bind("Light", "MinLightLevel", 0.15f, ModLocale.Tr("config.light.minlightlevel.desc"));
            GlassesBreakFallDistanceSet = Config.Bind("Fragile", "BreakFallDistance", 10f, ModLocale.Tr("config.fragile.breakDistance.desc"));
            GlassesMaxFallDistanceSet = Config.Bind("Fragile", "MaxFallDistance", 20f, ModLocale.Tr("config.fragile.maxDistance.desc"));

            //联机兼容
            MultiplayerSupportSet = Config.Bind("Compatibility", "MultiplayerSupport", true, ModLocale.Tr("config.compat.multiplayer.desc"));
            SyncConfigSet = Config.Bind("Compatibility", "SyncConfigInMultiplayer", true, ModLocale.Tr("config.compat.syncConfig.desc"));
            HostOnlyShardsSet = Config.Bind("Compatibility", "HostOnlyShards", true, ModLocale.Tr("config.compat.hostOnlyShards.desc"));
            PreferLocalBodySet = Config.Bind("Compatibility", "PreferLocalPlayerBody", true, ModLocale.Tr("config.compat.localBody.desc"));
            HostOnlyWorldItemsSet = Config.Bind("Compatibility", "HostOnlyWorldItemDamage", true, ModLocale.Tr("config.compat.hostOnlyWorldItems.desc"));

            //后期效果
            EnableBlurEffectSet = Config.Bind("Effects", "EnableBlurEffect", true, ModLocale.Tr("config.effects.enable.desc"));
            BlurAtZeroSet = Config.Bind("Effects", "BlurAtZero", 15f, ModLocale.Tr("config.effects.blurZero.desc"));
            BlurAtMaxSet = Config.Bind("Effects", "BlurAtMax", 50f, ModLocale.Tr("config.effects.blurMax.desc"));
            GlobalBlurStartSet = Config.Bind("Effects", "GlobalBlurStart", 0.66f, ModLocale.Tr("config.effects.globalStart.desc"));
            BlackoutStartSet = Config.Bind("Effects", "BlackoutStart", 1f, ModLocale.Tr("config.effects.blackoutStart.desc"));
            BeamWidthSet = Config.Bind("Effects", "BeamWidth", 0.3f, ModLocale.Tr("config.effects.beamWidth.desc"));
            NightvisionStrengthSet = Config.Bind("Effects", "NightvisionStrength", 1f, ModLocale.Tr("config.effects.nightvision.desc"));
            ClearRadiusSet = Config.Bind("Effects", "ClearRadius", 3f, ModLocale.Tr("config.effects.clearRadius.desc"));

            //UI
            UiToggleKey = Config.Bind("UI", "ToggleKey", new KeyboardShortcut(KeyCode.F1), ModLocale.Tr("config.ui.toggleKey.desc"));

            //更新检查
            CheckUpdatesSet = Config.Bind("Update", "CheckForUpdates", true, ModLocale.Tr("config.update.check.desc"));

            localizedEntries = new ConfigEntryBase[]
            {
                EnableNearsighted, EnableNightvision,
                NearsightednessTimeMultiplier, NightvisionTimeMultiplier,
                NearsightednessGainMultiplier, NightvisionGainMultiplier,
                CloseRangeSet, MinLightLevelSet,
                GlassesBreakFallDistanceSet, GlassesMaxFallDistanceSet,
                MultiplayerSupportSet, SyncConfigSet, HostOnlyShardsSet, PreferLocalBodySet, HostOnlyWorldItemsSet,
                EnableBlurEffectSet, BlurAtZeroSet, BlurAtMaxSet, GlobalBlurStartSet,
                BlackoutStartSet, BeamWidthSet, NightvisionStrengthSet, ClearRadiusSet,
                UiToggleKey, CheckUpdatesSet
            };
            localizedEntryKeys = new string[]
            {
                "config.general.enableNearsighted.desc", "config.general.enableNightvision.desc",
                "config.multipliers.nearsightednessTime.desc", "config.multipliers.nightvisionTime.desc",
                "config.multipliers.nearsightednessGain.desc", "config.multipliers.nightvisionGain.desc",
                "config.closerange.desc", "config.light.minlightlevel.desc",
                "config.fragile.breakDistance.desc", "config.fragile.maxDistance.desc",
                "config.compat.multiplayer.desc", "config.compat.syncConfig.desc",
                "config.compat.hostOnlyShards.desc", "config.compat.localBody.desc",
                "config.compat.hostOnlyWorldItems.desc",
                "config.effects.enable.desc", "config.effects.blurZero.desc",
                "config.effects.blurMax.desc", "config.effects.globalStart.desc",
                "config.effects.blackoutStart.desc", "config.effects.beamWidth.desc",
                "config.effects.nightvision.desc", "config.effects.clearRadius.desc",
                "config.ui.toggleKey.desc",
                "config.update.check.desc"
            };

            ModLocale.LanguageChanged += OnLanguageChanged;
            ApplyConfigLocalization(false);

            if (!newConfigExisted) MigrateLegacyConfig();

            ApplyRuntimeConfig();

            try
            {
                harmony = new Harmony("NearsightedMod");
                harmony.PatchAll(typeof(Patch_Body_Ragdoll));
                harmony.PatchAll(typeof(Patch_Utils_Create_GlassShards));
                harmony.PatchAll(typeof(Patch_Body_Attack_GlassToolSkillGuard));
                harmony.PatchAll(typeof(Patch_Skills_AddExp_GlassToolSkillGuard));
                harmony.PatchAll(typeof(Patch_Recipe_Visible_ModRecipes));
                harmony.PatchAll(typeof(Patch_Item_Update_BreakShards));
            }
            catch (Exception e) { Log.LogWarning("[Nearsighted] " + ModLocale.Fmt("log.harmonyFailed", e.Message)); }

            LoadAssets();
            RegisterItemsAndRecipes();

            StartCoroutine(ConstantCameraWatcher());
            StartCoroutine(CheckForUpdatesWhenReady());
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
            IconGlassShard = LoadEmbeddedSprite("Images.glass_shard.png", 2, 100f);
            IconGlassPickaxe = LoadEmbeddedSprite("Images.glass_pickaxe.png", 2, 34f);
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
                    specialKnown = false,
                    result = new RecipeResult { id = "thin_lens", amount = 7 },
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
                    specialKnown = false,
                    result = new RecipeResult { id = "thick_lens", amount = 7 },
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
                    specialKnown = false,
                    result = new RecipeResult { id = "myopia_glasses", amount = 10 },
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
                    specialKnown = false,
                    result = new RecipeResult { id = "advanced_myopia_glasses", amount = 15 },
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
                        value = 20,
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
                            ConditionLossOnHit = 1f / 15f        //每次命中掉 1/15 耐久，可用 15 次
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

                ItemRegistry.Register(
                    "glass_pickaxe",
                    new CustomItemInfo
                    {
                        fullName = ModLocale.Tr("item.glass_pickaxe.name"),
                        description = ModLocale.Tr("item.glass_pickaxe.desc"),
                        category = "tool",
                        WorldSpawnPerChunk = 0.01f,
                        tags = "tool,cangetwet",
                        slotRotation = -90f,
                        usable = true,
                        onlyHoldInHands = true,
                        SpawnFrequency = 1,
                        DropPool = DropPool.DropCapsule | DropPool.AllTraders,
                        usableWithLMB = true,
                        usableOnLimb = true,
                        autoAttack = true,
                        destroyAtZeroCondition = true,
                        weight = 2f,
                        value = 20,
                        VisualOffset = new Vector2(1.5f, 0f),
                        Tool = new ToolProperties
                        {
                            Damage = 100f,                       //攻击伤害
                            StructuralDamage = 500000f,            //挖掘方块伤害
                            Cooldown = 0.4f,                     //攻击冷却
                            AttackCooldownMultiplier = 0.2286f,  //挖掘冷却倍率
                            Distance = 4.5f,                     //攻击距离
                            KnockBack = 200f,                    //命中冲量
                            StaminaUse = 0.5f,                   //体力消耗
                            ConditionLossOnHit = 1f / 150f       //每次命中掉 1/150 耐久，可用 150 次
                        }
                    },
                    IconGlassPickaxe
                );

                RecipeRegistry.Register(new Recipe
                {
                    INT = 12,
                    specialKnown = false,
                    result = new RecipeResult { id = "glass_sword", amount = 12 },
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

                RecipeRegistry.Register(new Recipe
                {
                    INT = 12,
                    specialKnown = false,
                    result = new RecipeResult { id = "glass_pickaxe", amount = 12 },
                    items = new List<RecipeItem>
                    {
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "glass_shard", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "scrappanel", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "scrappanel", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "scrappanel", minimumCondition = 0.1f }
                    },
                    category = Recipes.RecipeCategory.Tools
                });
            }
            catch (Exception e) { Log.LogWarning("[Nearsighted] " + ModLocale.Fmt("log.registerFailed", e.Message)); }
        }

        ///<summary>把消息写进 BepInEx 日志，同时显示在游戏内控制台。</summary>
        private static void ConsoleLog(string message)
        {
            Log?.LogInfo(message);

            try
            {
                ConsoleScript script = ConsoleScript.instance;
                if (script == null) return;

                MethodInfo logMethod = typeof(ConsoleScript).GetMethod("LogToConsole", BindingFlags.Instance | BindingFlags.NonPublic);
                logMethod?.Invoke(script, new object[] { message });
            }
            catch { }
        }

        private static string GetModVersion()
        {
            try
            {
                Version version = Assembly.GetExecutingAssembly().GetName().Version;
                if (version != null) return version.ToString(3);
            }
            catch { }
            return "1.0.0";
        }

        ///<summary>启动后向 GitHub Releases 查询本模组版本，只在控制台提示，不下载也不自动更新。</summary>
        private IEnumerator CheckForUpdatesWhenReady()
        {
            float waited = 0f;
            while (waited < 20f && (ConsoleScript.instance == null || PlayerCamera.main == null))
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(2f);

            if (CheckUpdatesSet == null || !CheckUpdatesSet.Value) yield break;

            string current = GetModVersion();
            string latest = null;
            string error = null;

            using (UnityWebRequest request = UnityWebRequest.Get("https://api.github.com/repos/DLMXFaster/Nearsighted/releases?per_page=5"))
            {
                request.SetRequestHeader("User-Agent", "NearsightedMod");
                request.SetRequestHeader("Accept", "application/vnd.github+json");
                request.timeout = 15;
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    error = request.responseCode + " " + request.error;
                }
                else
                {
                    try
                    {
                        JArray releases = JArray.Parse(request.downloadHandler.text);
                        for (int i = 0; i < releases.Count; i++)
                        {
                            JObject release = releases[i] as JObject;
                            if (release == null) continue;
                            if (release.Value<bool?>("draft") ?? false) continue;

                            string tag = release.Value<string>("tag_name");
                            if (string.IsNullOrEmpty(tag)) tag = release.Value<string>("name");
                            if (string.IsNullOrEmpty(tag)) continue;
                            tag = NormalizeVersion(tag);

                            if (string.IsNullOrEmpty(latest) || CompareVersions(tag, latest) > 0) latest = tag;
                        }
                    }
                    catch (Exception e) { error = e.Message; }
                }
            }

            if (string.IsNullOrEmpty(latest))
            {
                if (error != null) ConsoleLog(ModLocale.Tr("console.updateFailed"));
                else ConsoleLog(ModLocale.Tr("console.updateNoRelease"));
                yield break;
            }

            if (CompareVersions(latest, current) > 0)
                ConsoleLog(ModLocale.Fmt("console.updateAvailable", latest, current));
            else
                ConsoleLog(ModLocale.Fmt("console.updateLatest", latest));
        }

        private static string NormalizeVersion(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            value = value.Trim();
            if (value.Length > 0 && (value[0] == 'v' || value[0] == 'V')) value = value.Substring(1);
            return value.Trim();
        }

        private static int CompareVersions(string a, string b)
        {
            int[] pa = ParseVersion(a);
            int[] pb = ParseVersion(b);
            int length = Mathf.Max(pa.Length, pb.Length);

            for (int i = 0; i < length; i++)
            {
                int va = i < pa.Length ? pa[i] : 0;
                int vb = i < pb.Length ? pb[i] : 0;
                if (va != vb) return va > vb ? 1 : -1;
            }
            return 0;
        }

        private static int[] ParseVersion(string value)
        {
            List<int> parts = new List<int>();
            if (string.IsNullOrEmpty(value)) return parts.ToArray();

            string current = string.Empty;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsDigit(c)) current += c;
                else if (current.Length > 0)
                {
                    int n;
                    if (int.TryParse(current, out n)) parts.Add(n);
                    current = string.Empty;
                }
            }
            if (current.Length > 0)
            {
                int n;
                if (int.TryParse(current, out n)) parts.Add(n);
            }
            return parts.ToArray();
        }

        ///<summary>把配置项当前值同步到运行时字段，UI 改完立即调用。</summary>
        public static void ApplyRuntimeConfig()
        {
            if (EnableNearsighted == null) return;

            Cfg_EnableNearsighted = EnableNearsighted.Value;
            Cfg_EnableNightvision = EnableNightvision.Value;
            Cfg_MyopiaTimeMult = NearsightednessTimeMultiplier.Value;
            Cfg_MyopiaGainMult = NearsightednessGainMultiplier.Value;
            Cfg_NightTimeMult = NightvisionTimeMultiplier.Value;
            Cfg_NightGainMult = NightvisionGainMultiplier.Value;
            Cfg_CloseRange = Mathf.Max(0.01f, CloseRangeSet.Value);
            Cfg_MinLightLevel = Mathf.Clamp(MinLightLevelSet.Value, 0.001f, 5f);
            Cfg_GlassesBreakFallDistance = Mathf.Max(0.1f, GlassesBreakFallDistanceSet.Value);
            Cfg_GlassesMaxFallDistance = Mathf.Max(0.1f, GlassesMaxFallDistanceSet.Value);

            Cfg_MultiplayerSupport = MultiplayerSupportSet.Value;
            Cfg_SyncConfig = SyncConfigSet.Value;
            Cfg_HostOnlyShards = HostOnlyShardsSet.Value;
            Cfg_PreferLocalBody = PreferLocalBodySet.Value;
            Cfg_HostOnlyWorldItems = HostOnlyWorldItemsSet.Value;

            Cfg_EnableBlurEffect = EnableBlurEffectSet.Value;
            Cfg_BlurAtZero = Mathf.Max(0f, BlurAtZeroSet.Value);
            Cfg_BlurAtMax = Mathf.Max(0f, BlurAtMaxSet.Value);
            Cfg_GlobalBlurStart = Mathf.Clamp(GlobalBlurStartSet.Value, 0f, 0.99f);
            Cfg_BlackoutStart = Mathf.Clamp(BlackoutStartSet.Value, 0f, 1.99f);
            Cfg_BeamWidth = Mathf.Max(0.01f, BeamWidthSet.Value);
            Cfg_NightvisionStrength = Mathf.Max(0f, NightvisionStrengthSet.Value);
            Cfg_ClearRadius = Mathf.Max(0.1f, ClearRadiusSet.Value);

            multiplayerSyncPending = Cfg_MultiplayerSupport && Cfg_SyncConfig && !multiplayerSyncRegistered;

            var mgr = NearsightedManager.Instance;
            if (mgr != null)
            {
                mgr.MinLightLevel = Cfg_MinLightLevel;
                mgr.GlassesBreakFallDistance = Cfg_GlassesBreakFallDistance;
                mgr.GlassesMaxFallDistance = Cfg_GlassesMaxFallDistance;
                mgr.PlayerRadiusWorld = Cfg_ClearRadius;
            }
        }

        ///<summary>把所有配置项恢复为默认值并立即生效，供设置界面的重置按钮使用。</summary>
        public static void ResetConfigToDefaults()
        {
            var entries = localizedEntries;
            if (entries == null) return;

            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i];
                if (entry == null) continue;

                if (entry is ConfigEntry<bool>) ((ConfigEntry<bool>)entry).Value = (bool)entry.DefaultValue;
                else if (entry is ConfigEntry<float>) ((ConfigEntry<float>)entry).Value = (float)entry.DefaultValue;
                else if (entry is ConfigEntry<string>) ((ConfigEntry<string>)entry).Value = (string)entry.DefaultValue;
                else if (entry is ConfigEntry<KeyboardShortcut>) ((ConfigEntry<KeyboardShortcut>)entry).Value = (KeyboardShortcut)entry.DefaultValue;
            }

            if (instance != null) instance.Config.Save();
            ApplyRuntimeConfig();
        }

        ///<summary>没有 NearsightedMod.cfg 时，尝试从旧版本配置文件迁移已有设置。</summary>
        private void MigrateLegacyConfig()
        {
            string[] legacyNames =
            {
                "Beta_v0.8.0_Nearsighted.cfg",
                "Beta_v0.7.5_Nearsighted.cfg",
                "Beta_v0.7.2_Nearsighted.cfg",
                "Beta_v0.7.1_Nearsighted.cfg"
            };

            try
            {
                string legacyPath = null;
                for (int i = 0; i < legacyNames.Length; i++)
                {
                    string candidate = Path.Combine(Paths.ConfigPath, legacyNames[i]);
                    if (File.Exists(candidate)) { legacyPath = candidate; break; }
                }
                if (legacyPath == null) return;

                var old = new ConfigFile(legacyPath, false);
                var entries = localizedEntries;
                if (entries == null) return;

                for (int i = 0; i < entries.Length; i++)
                {
                    ConfigEntryBase target = entries[i];
                    if (target == null) continue;

                    CopyLegacyEntry(old, target);
                }

                Config.Save();
                Log?.LogInfo("[Nearsighted] " + ModLocale.Fmt("log.configMigrated", legacyPath));
            }
            catch (Exception e) { Log?.LogWarning("[Nearsighted] " + ModLocale.Fmt("log.configMigrateFailed", e.Message)); }
        }

        private static void CopyLegacyEntry(ConfigFile old, ConfigEntryBase target)
        {
            if (target is ConfigEntry<bool>)
            {
                ConfigEntry<bool> source;
                if (old.TryGetEntry(target.Definition, out source)) ((ConfigEntry<bool>)target).Value = source.Value;
            }
            else if (target is ConfigEntry<float>)
            {
                ConfigEntry<float> source;
                if (old.TryGetEntry(target.Definition, out source)) ((ConfigEntry<float>)target).Value = source.Value;
            }
            else if (target is ConfigEntry<string>)
            {
                ConfigEntry<string> source;
                if (old.TryGetEntry(target.Definition, out source)) ((ConfigEntry<string>)target).Value = source.Value;
            }
            else if (target is ConfigEntry<KeyboardShortcut>)
            {
                ConfigEntry<KeyboardShortcut> source;
                if (old.TryGetEntry(target.Definition, out source)) ((ConfigEntry<KeyboardShortcut>)target).Value = source.Value;
            }
        }

        ///<summary>延迟注册联机配置同步，等 casualties-together 加载完成。</summary>
        private static void TryRegisterMultiplayerSync()
        {
            if (!multiplayerSyncPending || multiplayerSyncRegistered) return;

            try
            {
                if (!MultiplayerApi.IsAvailable) return;

                MultiplayerApi.RegisterSyncModule("nearsighted", CaptureConfigSnapshot, ApplyConfigSnapshot);

                //客户端请求主机生成玻璃碎片（联机时只有主机的物品能同步给所有人）
                MultiplayerApi.RegisterServerHandler(NearsightedManager.ShardSpawnChannel, payload =>
                {
                    try
                    {
                        float x = payload?.Value<float?>("x") ?? 0f;
                        float y = payload?.Value<float?>("y") ?? 0f;
                        int min = payload?.Value<int?>("min") ?? 1;
                        int max = payload?.Value<int?>("max") ?? 1;
                        NearsightedManager.SpawnShardsLocal(new Vector2(x, y), min, max);
                    }
                    catch { }
                    return null;
                });
                multiplayerSyncRegistered = true;
                multiplayerSyncPending = false;
                Log?.LogInfo("[Nearsighted] " + ModLocale.Tr("log.mpSyncRegistered"));
            }
            catch (Exception e)
            {
                multiplayerSyncPending = false;
                Log?.LogWarning("[Nearsighted] " + ModLocale.Fmt("log.mpSyncFailed", e.Message));
            }
        }

        private static JObject CaptureConfigSnapshot()
        {
            return new JObject
            {
                ["enableNearsighted"] = Cfg_EnableNearsighted,
                ["enableNightvision"] = Cfg_EnableNightvision,
                ["myopiaTimeMult"] = Cfg_MyopiaTimeMult,
                ["myopiaGainMult"] = Cfg_MyopiaGainMult,
                ["nightTimeMult"] = Cfg_NightTimeMult,
                ["nightGainMult"] = Cfg_NightGainMult,
                ["closeRange"] = Cfg_CloseRange,
                ["minLightLevel"] = Cfg_MinLightLevel,
                ["breakFallDistance"] = Cfg_GlassesBreakFallDistance,
                ["maxFallDistance"] = Cfg_GlassesMaxFallDistance,
                ["enableBlur"] = Cfg_EnableBlurEffect,
                ["blurAtZero"] = Cfg_BlurAtZero,
                ["blurAtMax"] = Cfg_BlurAtMax,
                ["globalBlurStart"] = Cfg_GlobalBlurStart,
                ["blackoutStart"] = Cfg_BlackoutStart,
                ["beamWidth"] = Cfg_BeamWidth,
                ["nightvisionStrength"] = Cfg_NightvisionStrength,
                ["clearRadius"] = Cfg_ClearRadius,
                ["hostOnlyWorldItems"] = Cfg_HostOnlyWorldItems
            };
        }

        ///<summary>联机时以主机的配置为准。</summary>
        private static void ApplyConfigSnapshot(JObject snapshot)
        {
            if (snapshot == null) return;

            ApplySnapshotValue(snapshot, "enableNearsighted", EnableNearsighted);
            ApplySnapshotValue(snapshot, "enableNightvision", EnableNightvision);
            ApplySnapshotValue(snapshot, "myopiaTimeMult", NearsightednessTimeMultiplier);
            ApplySnapshotValue(snapshot, "myopiaGainMult", NearsightednessGainMultiplier);
            ApplySnapshotValue(snapshot, "nightTimeMult", NightvisionTimeMultiplier);
            ApplySnapshotValue(snapshot, "nightGainMult", NightvisionGainMultiplier);
            ApplySnapshotValue(snapshot, "closeRange", CloseRangeSet);
            ApplySnapshotValue(snapshot, "minLightLevel", MinLightLevelSet);
            ApplySnapshotValue(snapshot, "breakFallDistance", GlassesBreakFallDistanceSet);
            ApplySnapshotValue(snapshot, "maxFallDistance", GlassesMaxFallDistanceSet);
            ApplySnapshotValue(snapshot, "enableBlur", EnableBlurEffectSet);
            ApplySnapshotValue(snapshot, "blurAtZero", BlurAtZeroSet);
            ApplySnapshotValue(snapshot, "blurAtMax", BlurAtMaxSet);
            ApplySnapshotValue(snapshot, "globalBlurStart", GlobalBlurStartSet);
            ApplySnapshotValue(snapshot, "blackoutStart", BlackoutStartSet);
            ApplySnapshotValue(snapshot, "beamWidth", BeamWidthSet);
            ApplySnapshotValue(snapshot, "nightvisionStrength", NightvisionStrengthSet);
            ApplySnapshotValue(snapshot, "clearRadius", ClearRadiusSet);
            ApplySnapshotValue(snapshot, "hostOnlyWorldItems", HostOnlyWorldItemsSet);

            ApplyRuntimeConfig();
            Log?.LogInfo("[Nearsighted] " + ModLocale.Tr("log.mpSyncApplied"));
        }

        private static void ApplySnapshotValue<T>(JObject snapshot, string key, ConfigEntry<T> entry)
        {
            if (snapshot == null || entry == null) return;

            JToken token = snapshot[key];
            if (token == null) return;

            try
            {
                T value = token.ToObject<T>();
                if (!EqualityComparer<T>.Default.Equals(entry.Value, value)) entry.Value = value;
            }
            catch { }
        }

        private IEnumerator ConstantCameraWatcher()
        {
            bool consoleRegistered = false;

            while (true)
            {
                yield return new WaitForSeconds(1f);

                //主菜单里没有 NearsightedManager，也要能跟着游戏切语言
                ModLocale.Tick();

                //casualties-together 可能比本模组后加载，联机同步延迟注册
                TryRegisterMultiplayerSync();

                if (!consoleRegistered && ConsoleScript.instance != null && ConsoleScript.Commands.Count > 0)
                {
                    RegisterConsoleCommands();
                    consoleRegistered = true;
                }

                //在游戏内控制台显示模组已加载（控制台重建时重新写一次）
                if (ConsoleScript.instance != null && ConsoleScript.instance != loggedConsole)
                {
                    loggedConsole = ConsoleScript.instance;
                    ConsoleLog(ModLocale.Fmt("console.loaded", GetModVersion()));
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

                            var ui = cam.gameObject.GetComponent<NearsightedUI>();
                            if (ui == null) ui = cam.gameObject.AddComponent<NearsightedUI>();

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