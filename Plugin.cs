using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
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
    [BepInPlugin("Beta_v0.7.0_Nearsighted", "Nearsighted", "0.7.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        // 配置项
        public static ConfigEntry<bool> EnableNearsighted;
        public static ConfigEntry<bool> EnableNightvision;
        public static ConfigEntry<float> NearsightednessTimeMultiplier;
        public static ConfigEntry<float> NightvisionTimeMultiplier;
        public static ConfigEntry<float> NearsightednessGainMultiplier;
        public static ConfigEntry<float> NightvisionGainMultiplier;
        public static ConfigEntry<float> CloseRangeSet;


        public static bool Cfg_EnableNearsighted;
        public static bool Cfg_EnableNightvision;
        public static float Cfg_MyopiaTimeMult;
        public static float Cfg_MyopiaGainMult;
        public static float Cfg_NightTimeMult;
        public static float Cfg_NightGainMult;
        public static float Cfg_CloseRange;

        // 贴图资源
        public static Sprite IconMyopia;
        public static Sprite IconBlindness;
        public static Sprite IconGlasses;
        public static Sprite IconAdvancedGlasses;
        public static Sprite IconNightvision;
        public static Sprite IconThinLens;
        public static Sprite IconThickLens;
        public static Sprite IconRollWood;

        private void Awake()
        {
            Log = Logger;
            Log.LogInfo("[Nearsighted] Nearsighted loading... (Beta v0.7.0)");

            // 初始化配置文件
            EnableNearsighted = Config.Bind("General", "EnableNearsighted", true, "是否启用近视系统");
            EnableNightvision = Config.Bind("General", "EnableNightvision", true, "是否启用夜视系统");

            NearsightednessTimeMultiplier = Config.Bind("Multipliers", "NearsightednessTimeMultiplier", 1.0f, "近视累积时间倍率（越小越快，正常300秒 * 倍率）");
            NightvisionTimeMultiplier = Config.Bind("Multipliers", "NightvisionTimeMultiplier", 1.0f, "夜视累积时间倍率（越小越快，正常120秒 * 倍率）");

            NearsightednessGainMultiplier = Config.Bind("Multipliers", "NearsightednessGainMultiplier", 1.0f, "近视增长倍率");
            NightvisionGainMultiplier = Config.Bind("Multipliers", "NightvisionGainMultiplier", 1.0f, "夜视增长倍率");
            NightvisionGainMultiplier = Config.Bind("Multipliers", "NightvisionGainMultiplier", 1.0f, "夜视增长倍率");
            CloseRangeSet = Config.Bind("CloseRange", "CloseRangeSet", 1.0f , "近视判断范围（越小越短，正常10 * 倍率）");

            Cfg_EnableNearsighted = EnableNearsighted.Value;
            Cfg_EnableNightvision = EnableNightvision.Value;
            Cfg_MyopiaTimeMult = NearsightednessTimeMultiplier.Value;
            Cfg_MyopiaGainMult = NearsightednessGainMultiplier.Value;
            Cfg_NightTimeMult = NightvisionTimeMultiplier.Value;
            Cfg_NightGainMult = NightvisionGainMultiplier.Value;
            Cfg_CloseRange = CloseRangeSet.Value;

            LoadAssets();
            RegisterItemsAndRecipes();

            StartCoroutine(ConstantCameraWatcher());
        }

        private void LoadAssets()
        {
            IconThickLens = LoadEmbeddedSprite("Images.thick_lens.png", 1, 100f);
            IconMyopia = LoadEmbeddedSprite("Images.IconMyopia.png", 1, 100f);
            IconBlindness = LoadEmbeddedSprite("Images.IconBlindness.png", 1, 100f);
            IconNightvision = LoadEmbeddedSprite("Images.IconNightvision.png", 1, 100f);
            IconGlasses = LoadEmbeddedSprite("Images.glasses.png", 4, 34f);
            IconAdvancedGlasses = LoadEmbeddedSprite("Images.advanced_glasses.png", 4, 34f);
            IconThinLens = LoadEmbeddedSprite("Images.thin_lens.png", 1, 34f);
            IconRollWood = LoadEmbeddedSprite("Images.roll_wood.png", 1, 34f);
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
                Log.LogError($"加载图片 {resourceName} 失败: {e.Message}");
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
                        fullName = "滚木",
                        description = "（无法显示）",
                        category = "material",
                        weight = 0.0f,
                        value = 0
                    },
                    IconRollWood
                );

                ItemRegistry.Register(
                    "thin_lens",
                    new CustomItemInfo
                    {
                        fullName = "薄的镜片",
                        description = "一块经过精心打磨的玻璃透镜，用于制作光学设备。",
                        category = "material",
                        weight = 0.1f,
                        value = 20
                    },
                    IconThinLens
                );

                ItemRegistry.Register(
                    "thick_lens",
                    new CustomItemInfo
                    {
                        fullName = "厚的镜片",
                        description = "一块经过精心打磨的玻璃透镜，用于制作光学设备。",
                        category = "material",
                        weight = 0.1f,
                        value = 20
                    },
                    IconThickLens
                );

                RecipeRegistry.Register(new Recipe
                {
                    INT = 0,
                    specialKnown = true,
                    result = new RecipeResult { id = "rollwood", amount = 1 },
                    items = new List<RecipeItem> { },
                    category = Recipes.RecipeCategory.Materials
                });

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
                        fullName = "差一点的眼镜",
                        description = "一副能稍微缓解近视的眼镜。",
                        category = "tool",
                        wearable = true,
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
                        fullName = "好一点的眼镜",
                        description = "一副能大幅缓解近视的眼镜。",
                        category = "tool",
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
            }
            catch (Exception e) { Log.LogWarning($"[Nearsighted] 注册失败: {e.Message}"); }
        }

        private IEnumerator ConstantCameraWatcher()
        {
            bool consoleRegistered = false;

            while (true)
            {
                yield return new WaitForSeconds(1f);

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

                            Log.LogInfo("[Nearsighted] 监测到新相机，已成功重新挂载组件");
                        }
                    }
                }
            }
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

                autofill.Add(0, new List<string> { "nearsightedness_prescription", "nightvision", "trigger_daze" , "Current_parameters" });

                Command cmd = new Command(
                    "nearsighted",
                    "控制近视或夜视参数。",
                    delegate (string[] args)
                    {
                        if (args.Length >= 2)
                        {
                            if (args[1] == "Current_parameters")
                            {
                                LogToGameConsole($"<color=green>[Nearsighted] 目前参数：\n近视度: {NearsightedManager.Instance.CurrentNearsightedness} \n夜视度: {NearsightedManager.Instance.CurrentNightvision} \n清晰最大距离:{NearsightedManager.Instance.CurrentMaxRayDistance}</color>");
                            }
                            if (args[1] == "trigger_daze")
                            {
                                if (NearsightedManager.Instance != null)
                                {
                                    NearsightedManager.Instance.TriggerDaze();
                                    LogToGameConsole("<color=green>[Nearsighted] 已强制触发恍惚状态。</color>");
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
                                        LogToGameConsole($"<color=green>[Nearsighted] 近视度已设为: {val:F2}。</color>");
                                    }
                                    else if (args[1] == "nightvision")
                                    {
                                        NearsightedManager.Instance.SetNightvision(val);
                                        LogToGameConsole($"<color=green>[Nearsighted] 夜视值已设为: {val:F2}。</color>");
                                    }
                                }
                            }
                        }
                    },
                    autofill,
                    new ValueTuple<string, string>[]
                    {
                        new ValueTuple<string, string>("string", "nearsightedness_prescription / nightvision / trigger_daze"),
                        new ValueTuple<string, string>("float", "0.0 到 2.0")
                    }
                );
                ConsoleScript.Commands.Add(cmd);
            }
            catch (Exception e) { Log.LogWarning($"[Nearsighted] 控制台注册失败: {e.Message}"); }
        }
    }
}