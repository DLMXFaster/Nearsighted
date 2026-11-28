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

namespace Nearsighted
{
    [BepInPlugin("com.DLMXFaster.nearsighted", "Nearsighted", "0.5.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        // 配置项
        public static ConfigEntry<bool> EnableNearsighted;
        public static ConfigEntry<bool> EnableNightvision;
        public static ConfigEntry<float> NearsightednessGainMultiplier;
        public static ConfigEntry<float> NightvisionGainMultiplier;

        // 贴图资源
        public static Sprite IconMildMyopia;
        public static Sprite IconModerateMyopia;
        public static Sprite IconSevereMyopia;
        public static Sprite IconMildBlindness;
        public static Sprite IconModerateBlindness;
        public static Sprite IconSevereBlindness;
        public static Sprite IconGlasses;
        public static Sprite IconNightvision;
        public static Sprite IconAdvancedGlasses;

        private void Awake()
        {
            Log = Logger;
            Log.LogInfo("[Nearsighted] Nearsighted loading... (Beta v0.5.0)");

            // 初始化配置文件
            EnableNearsighted = Config.Bind("General", "EnableNearsighted", true, "是否启用近视系统");
            EnableNightvision = Config.Bind("General", "EnableNightvision", true, "是否启用夜视系统");
            NearsightednessGainMultiplier = Config.Bind("Multipliers", "NearsightednessGainMultiplier", 1.0f, "近视增长倍率");
            NightvisionGainMultiplier = Config.Bind("Multipliers", "NightvisionGainMultiplier", 1.0f, "夜视增长倍率");

            LoadAssets();
            RegisterItemsAndRecipes();

            // 启动常驻监听协程，用于在切换场景或重载存档时重新挂载组件
            StartCoroutine(ConstantCameraWatcher());
        }

        private void LoadAssets()
        {
            // 状态图标使用默认大小
            IconMildMyopia = LoadEmbeddedSprite("Images.IconMildMyopia.png", 1, 100f);
            IconModerateMyopia = LoadEmbeddedSprite("Images.IconModerateMyopia.png", 1, 100f);
            IconSevereMyopia = LoadEmbeddedSprite("Images.IconSevereMyopia.png", 1, 100f);
            IconMildBlindness = LoadEmbeddedSprite("Images.IconMildBlindness.png", 1, 100f);
            IconModerateBlindness = LoadEmbeddedSprite("Images.IconModerateBlindness.png", 1, 100f);
            IconSevereBlindness = LoadEmbeddedSprite("Images.IconSevereBlindness.png", 1, 100f);
            IconNightvision = LoadEmbeddedSprite("Images.IconNightvision.png", 1, 100f);

            // 原版眼镜
            IconGlasses = LoadEmbeddedSprite("Images.glasses.png", 4, 34f);

            // 高级眼镜
            IconAdvancedGlasses = LoadEmbeddedSprite("Images.advanced_glasses.png", 4, 34f);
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

                    // 保持像素画质感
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
                // ==========================================
                // 1. 注册“差一点的眼镜”
                // ==========================================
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
                        wearSlotId = "head",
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
                        new RecipeItem { specificId = "flexiglass", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "flexiglass", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "processedcopper", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "canvas", minimumCondition = 0.1f }
                    },
                    category = Recipes.RecipeCategory.Utilities
                });

                // ==========================================
                // 2. 注册“好一点的眼镜”
                // ==========================================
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
                        wearSlotId = "head",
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
                        new RecipeItem { specificId = "flexiglass", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "flexiglass", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "processedcopper", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "canvas", minimumCondition = 0.1f },
                        new RecipeItem { specificId = "titaniumsheet", minimumCondition = 0.1f }
                    },
                    category = Recipes.RecipeCategory.Utilities
                });

                Log.LogInfo("[Nearsighted] 两副眼镜及其配方注册成功！");
            }
            catch (Exception e) { Log.LogWarning($"[Nearsighted] 注册失败: {e.Message}"); }
        }

        private IEnumerator ConstantCameraWatcher()
        {
            bool consoleRegistered = false;

            while (true)
            {
                // 每隔 1 秒检查一次，避免频繁占用主线程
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

                            Log.LogInfo("[Nearsighted] 监测到新相机，已成功重新挂载组件！");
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
                autofill.Add(0, new List<string> { "nearsightedness_prescription", "nightvision" });

                Command cmd = new Command(
                    "nearsighted",
                    "控制近视或夜视参数。",
                    delegate (string[] args)
                    {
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
                    },
                    autofill,
                    new ValueTuple<string, string>[]
                    {
                        new ValueTuple<string, string>("string", "nearsightedness_prescription 或 nightvision"),
                        new ValueTuple<string, string>("float", "0.0 到 2.0")
                    }
                );
                ConsoleScript.Commands.Add(cmd);
            }
            catch (Exception e) { Log.LogWarning($"[Nearsighted] 控制台注册失败: {e.Message}"); }
        }
    }
}