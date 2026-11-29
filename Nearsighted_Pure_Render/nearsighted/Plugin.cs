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
    [BepInPlugin("com.DLMXFaster.nearsighted.pure", "Nearsighted Pure Render", "0.6.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        public static ConfigEntry<bool> EnableNearsighted;
        public static ConfigEntry<bool> EnableNightvision;

        public static ConfigEntry<float> ConfigNearsightedness;
        public static ConfigEntry<float> ConfigNightvision;

        private void Awake()
        {
            Log = Logger;
            Log.LogInfo("[Nearsighted] Pure Render loading... Nearsighted Beta v0.6.0");

            // 基础开关配置
            EnableNearsighted = Config.Bind("General", "EnableNearsighted", true, "是否启用近视渲染");
            EnableNightvision = Config.Bind("General", "EnableNightvision", true, "是否启用夜视渲染");

            ConfigNearsightedness = Config.Bind("Gameplay", "NotDebuff_Nearsightedness", 0.0f, "当前近视度数 (0.0 - 2.0)");
            ConfigNightvision = Config.Bind("Gameplay", "NotDebuff_Nightvision", 0.0f, "当前夜视值 (0.0 - 2.0)");

            StartCoroutine(ConstantCameraWatcher());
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

                            Log.LogInfo("[Nearsighted] 纯渲染组件挂载成功");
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