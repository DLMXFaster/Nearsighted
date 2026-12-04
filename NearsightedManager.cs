using UnityEngine;
using CUCoreLib.Registries;
using System.Reflection;
using System;
using System.Collections;
using CUCoreLib.Helpers;
using UnityEngine.PlayerLoop;

namespace Nearsighted
{
    public class NearsightedManager : MonoBehaviour
    {
        public static NearsightedManager Instance { get; private set; }
        public float CurrentMaxRayDistance { get; private set; }

        public Vector2 PlayerScreenPos { get; private set; }
        public Vector2 RayEndScreenPos { get; private set; }
        public Camera GameCamera { get; private set; }

        [Header("视野基础设置")]
        public float PlayerRadiusWorld = 3f;
        public float CloseRange = 10f;
        public float MaxRayDistance = 30f;

        [Header("近视系统设置")]
        public float NormalDegradationTime = 300f;
        public float LightDegradationTime = 120f;
        public float DegradationSpeed = 0.1f;
        private float closeTimer = 0f;

        [Header("夜视系统设置")]
        public float NightvisionMax = 2.0f;
        public float NightvisionGainRate = 0.05f;
        public float NightvisionLossRate = 0.1f;
        private float darknessTimer = 0f;

        [Header("恍惚症状设置")]
        public float DazeInterval = 60f;
        public float DazeMinChance = 0.1f;
        public float DazeMaxChance = 1.0f;
        private float dazeTimer = 0f;

        private bool isDazeActive = false;
        private float dazeTotalDuration = 0f;
        private float dazeTimerCurrent = 0f;
        private float dazeStartConsciousness = 30f;

        public float GlassesBonus = 0f;

        public float CurrentNearsightedness
        {
            get
            {
                if (playerCamera == null || playerCamera.body == null) return 0f;
                try
                {
                    float baseVal = playerCamera.body.GetStatus<NearsightedStatus>().Value;
                    return Mathf.Clamp(baseVal - GlassesBonus, 0f, 2f);
                }
                catch { return 0f; }
            }
        }

        public float CurrentNightvision
        {
            get
            {
                if (playerCamera == null || playerCamera.body == null) return 0f;
                try
                {
                    return playerCamera.body.GetStatus<NightvisionStatus>().Value;
                }
                catch { return 0f; }
            }
        }

        private PlayerCamera playerCamera;
        private Vector2 endVelocity = Vector2.zero;
        private Vector2 smoothedEndWorldPos;

        [Header("Focus Feel Settings")]
        public float beamLengthSmoothTime = 0.1f;

        private void Awake() { if (Instance == null) Instance = this; }
        public void Initialize(PlayerCamera pc, Camera c) { playerCamera = pc; GameCamera = c; }

        public void SetPrescription(float value)
        {
            if (playerCamera != null && playerCamera.body != null)
            {
                try
                {
                    playerCamera.body.GetStatus<NearsightedStatus>().Value = Mathf.Clamp(value, 0f, 2f);
                }
                catch { }
                closeTimer = 0f;
            }
        }

        public void SetNightvision(float value)
        {
            if (playerCamera != null && playerCamera.body != null)
            {
                try
                {
                    playerCamera.body.GetStatus<NightvisionStatus>().Value = Mathf.Clamp(value, 0f, NightvisionMax);
                }
                catch { }
                darknessTimer = 0f;
            }
        }

        public void TriggerDaze()
        {
            if (playerCamera == null || playerCamera.body == null) return;
            if (isDazeActive) return;

            isDazeActive = true;

            dazeTotalDuration = Mathf.Lerp(5f, 30f, Mathf.InverseLerp(0.66f, 2.0f, CurrentNearsightedness));
            dazeTimerCurrent = dazeTotalDuration;

            try
            {
                playerCamera.body.Ragdoll();
                Plugin.Log.LogInfo($"[Nearsighted] 触发了恍惚症状，持续时间 {dazeTotalDuration:F1} 秒。");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"[Nearsighted] 触发布娃娃失败: {e.Message}");
            }
        }

        private void Update()
        {
            if (playerCamera == null || playerCamera.body == null || GameCamera == null) return;

            NearsightedStatus nearStatus = null;
            NightvisionStatus nightStatus = null;

            try
            {
                nearStatus = playerCamera.body.GetStatus<NearsightedStatus>();
                nightStatus = playerCamera.body.GetStatus<NightvisionStatus>();
            }
            catch (System.Exception)
            {
                return;
            }

            if (nearStatus == null || nightStatus == null) return;

            Vector3 playerPos = playerCamera.body.gameObject.transform.position;
            PlayerScreenPos = GameCamera.WorldToScreenPoint(playerPos);

            Vector3 mouseScreen = Input.mousePosition;
            mouseScreen.z = Mathf.Abs(GameCamera.transform.position.z);
            Vector3 mouseWorld = GameCamera.ScreenToWorldPoint(mouseScreen);

            Vector2 playerPos2D = new Vector2(playerPos.x, playerPos.y);
            Vector2 mousePos2D = new Vector2(mouseWorld.x, mouseWorld.y);
            Vector2 direction = mousePos2D - playerPos2D;
            float mouseDistance = direction.magnitude;
            direction.Normalize();

            float limitFactor = Mathf.Clamp01(1f - CurrentNearsightedness);
            float currentMaxRay = MaxRayDistance * limitFactor;
            CurrentMaxRayDistance = currentMaxRay;
            float actualRayDist = Mathf.Min(mouseDistance, currentMaxRay);
            Vector2 targetEndPos = playerPos2D + direction * actualRayDist;

            bool lookingAtLight = false;

            if (actualRayDist > 0.2f)
            {
                Vector2 rayStart = playerPos2D + direction * 0.2f;
                RaycastHit2D[] hits = Physics2D.RaycastAll(rayStart, direction, actualRayDist - 0.2f);
                float minHitDist = actualRayDist;

                foreach (var hit in hits)
                {
                    if (!hit.collider.transform.IsChildOf(playerCamera.body.transform) && !hit.collider.isTrigger)
                    {
                        minHitDist = Mathf.Min(minHitDist, hit.distance + 0.2f);
                        if (hit.collider.GetComponent<LightItem>() != null) lookingAtLight = true;
                    }
                }
                targetEndPos = playerPos2D + direction * minHitDist;
            }

            float trueRayLength = Vector2.Distance(playerPos2D, targetEndPos);

            bool isSleeping = false;
            try
            {
                var sleepField = playerCamera.body.GetType().GetField("sleeping", BindingFlags.Public | BindingFlags.Instance)
                              ?? playerCamera.body.GetType().GetField("isSleeping", BindingFlags.Public | BindingFlags.Instance);
                if (sleepField != null) isSleeping = (bool)sleepField.GetValue(playerCamera.body);
            }
            catch { }

            if (isDazeActive)
            {
                dazeTimerCurrent -= Time.deltaTime;

                try
                {
                    var consciousnessField = playerCamera.body.GetType().GetField("consciousness", BindingFlags.Public | BindingFlags.Instance);
                    if (consciousnessField != null)
                    {
                        if (dazeTimerCurrent <= 0f)
                        {
                            isDazeActive = false;
                            consciousnessField.SetValue(playerCamera.body, 100f);
                        }
                        else
                        {
                            float progress = 1f - (dazeTimerCurrent / dazeTotalDuration);
                            float targetConsciousness = Mathf.Lerp(dazeStartConsciousness, 100f, progress);
                            consciousnessField.SetValue(playerCamera.body, targetConsciousness);
                        }
                    }
                }
                catch { }
            }

            if (Plugin.Cfg_EnableNearsighted)
            {
                if (trueRayLength <= CloseRange * Plugin.Cfg_CloseRange)
                {
                    if (isSleeping) closeTimer = 0f;
                    else
                    {
                        // 基础时间乘以倍率
                        float requiredTime = (lookingAtLight ? LightDegradationTime : NormalDegradationTime) * Plugin.Cfg_MyopiaTimeMult;
                        closeTimer += Time.deltaTime;
                        if (closeTimer >= requiredTime)
                        {
                            // 速度乘以增长倍率
                            nearStatus.Value = Mathf.Clamp(nearStatus.Value + Time.deltaTime * DegradationSpeed * Plugin.Cfg_MyopiaGainMult, 0f, 2f);
                        }
                    }
                }
                else closeTimer = 0f;

                ApplyMedicalPenalties();

                if (CurrentNearsightedness >= 0.66f && !isSleeping && !isDazeActive)
                {
                    dazeTimer += Time.deltaTime;
                    if (dazeTimer >= DazeInterval)
                    {
                        dazeTimer = 0f;
                        float dynamicChance = Mathf.Lerp(DazeMinChance, DazeMaxChance, Mathf.InverseLerp(0.66f, 2.0f, CurrentNearsightedness));

                        if (UnityEngine.Random.value < dynamicChance)
                        {
                            TriggerDaze();
                        }
                    }
                }
                else if (!isDazeActive)
                {
                    dazeTimer = 0f;
                }
            }

            if (Plugin.Cfg_EnableNightvision)
            {
                float effectiveNightvisionMax = NightvisionMax;
                if (CurrentNearsightedness > 1.0f)
                {
                    float penalty = Mathf.InverseLerp(1.0f, 2.0f, CurrentNearsightedness);
                    effectiveNightvisionMax = Mathf.Lerp(NightvisionMax, 0f, penalty);
                }

                bool isInDarkness = playerCamera.body.GetComponent<LightItem>() == null;
                if (isInDarkness)
                {
                    darknessTimer += Time.deltaTime;
                    // 基础等待时间（120秒）乘以时间倍率
                    if (darknessTimer >= 120f * Plugin.Cfg_NightTimeMult)
                    {
                        // 速度乘以增长倍率
                        nightStatus.Value = Mathf.MoveTowards(nightStatus.Value, effectiveNightvisionMax, NightvisionGainRate * Plugin.Cfg_NightGainMult * Time.deltaTime);
                    }

                    if (nightStatus.Value > effectiveNightvisionMax)
                    {
                        nightStatus.Value = Mathf.MoveTowards(nightStatus.Value, effectiveNightvisionMax, NightvisionLossRate * Time.deltaTime);
                    }
                }
                else
                {
                    darknessTimer = 0f;
                    nightStatus.Value = Mathf.MoveTowards(nightStatus.Value, 0f, NightvisionLossRate * Time.deltaTime);
                }
            }

            if (smoothedEndWorldPos == Vector2.zero) smoothedEndWorldPos = targetEndPos;
            smoothedEndWorldPos = Vector2.SmoothDamp(smoothedEndWorldPos, targetEndPos, ref endVelocity, beamLengthSmoothTime);
            RayEndScreenPos = GameCamera.WorldToScreenPoint(new Vector3(smoothedEndWorldPos.x, smoothedEndWorldPos.y, playerPos.z));

            UpdateMoodles();
        }

        private void ApplyMedicalPenalties()
        {
            float n = CurrentNearsightedness;
            if (n <= 0.66f) return;

            float penaltyFactor = Mathf.InverseLerp(0.66f, 2.0f, n);

            try
            {
                var happinessField = playerCamera.body.GetType().GetField("happiness", BindingFlags.Public | BindingFlags.Instance);
                if (happinessField != null)
                {
                    float currentHappiness = (float)happinessField.GetValue(playerCamera.body);
                    float newHappiness = Mathf.Max(-40f, currentHappiness - (0.1f * penaltyFactor * Time.deltaTime));
                    happinessField.SetValue(playerCamera.body, newHappiness);
                }

                if (n > 1.33f)
                {
                    var headLimb = playerCamera.body.LimbByName("Head");
                    if (headLimb != null)
                    {
                        var limbPainField = headLimb.GetType().GetField("pain", BindingFlags.Public | BindingFlags.Instance);
                        if (limbPainField != null)
                        {
                            float currentLimbPain = (float)limbPainField.GetValue(headLimb);
                            float newLimbPain = Mathf.Min(40f, currentLimbPain + (1.0f * penaltyFactor * Time.deltaTime));
                            limbPainField.SetValue(headLimb, newLimbPain);
                        }
                    }
                }
            }
            catch (Exception) { }
        }

        private void UpdateMoodles()
        {
            if (Plugin.Cfg_EnableNearsighted)
            {
                float n = CurrentNearsightedness;
                if (n > 0.01f)
                {
                    if (n > 0 && n <= 0.33f)
                        MoodleRegistry.AddMoodle(1, Plugin.IconMyopia, "轻度近视", $"远处的事物有些模糊。({n * 100}%)", false, true);
                    else if (n > 0.33f && n <= 0.66f)
                        MoodleRegistry.AddMoodle(2, Plugin.IconMyopia, "中度近视", $"视野边缘的清晰度在下降。({n * 100}%)", false, true);
                    else if (n > 0.66f && n <= 1.0f)
                        MoodleRegistry.AddMoodle(3, Plugin.IconMyopia, "重度近视", $"不戴眼镜几乎看不清路了。({n * 100}%)", false, true);
                    else if (n > 1.0f && n <= 1.33f)
                        MoodleRegistry.AddMoodle(2, Plugin.IconBlindness, "轻度失明", $"视野正在收缩。({(n - 1) * 100}%)", false, true);
                    else if (n > 1.33f && n <= 1.66f)
                        MoodleRegistry.AddMoodle(3, Plugin.IconBlindness, "中度失明", $"世界只剩模糊的光晕。({(n - 1) * 100}%)", false, true);
                    else if (n > 1.66f)
                        MoodleRegistry.AddMoodle(3, Plugin.IconBlindness, "重度失明", $"你什么都看不见了。({(n - 1) * 100}%)", true, true);
                }
            }

            if (Plugin.Cfg_EnableNightvision)
            {
                float nv = CurrentNightvision;
                if (nv > 0.1f)
                {
                    MoodleRegistry.AddMoodle(8, Plugin.IconNightvision, "夜视", $"你的眼睛逐渐适应了黑暗。({nv * 50}%)", false, false);
                }
            }
        }
    }
}