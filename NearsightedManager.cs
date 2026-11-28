using UnityEngine;
using CUCoreLib.Registries;
using System.Reflection;
using CUCoreLib.Helpers;

namespace Nearsighted
{
    public class NearsightedManager : MonoBehaviour
    {
        public static NearsightedManager Instance { get; private set; }

        public Vector2 PlayerScreenPos { get; private set; }
        public Vector2 RayEndScreenPos { get; private set; }
        public Camera GameCamera { get; private set; }

        [Header("视野基础设置")]
        public float PlayerRadiusWorld = 3f;
        public float CloseRange = 17f;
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

        [Header("聚焦平滑设置")]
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

        private void Update()
        {
            if (playerCamera == null || playerCamera.body == null || GameCamera == null) return;

            NearsightedStatus nearStatus = null;
            NightvisionStatus nightStatus = null;

            // 从 Body 获取存档状态，如果 CUCoreLib 未就绪则跳过本帧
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

            // 根据近视度数限制手电筒的最远照射距离
            float limitFactor = Mathf.Clamp01(1f - CurrentNearsightedness);
            float currentMaxRay = MaxRayDistance * limitFactor;
            float actualRayDist = Mathf.Min(mouseDistance, currentMaxRay);
            Vector2 targetEndPos = playerPos2D + direction * actualRayDist;

            bool lookingAtLight = false;

            // 发射 2D 射线检测障碍物和发光体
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

            // 检测玩家是否在睡觉
            bool isSleeping = false;
            try
            {
                var sleepField = playerCamera.body.GetType().GetField("isSleeping", BindingFlags.Public | BindingFlags.Instance);
                if (sleepField != null) isSleeping = (bool)sleepField.GetValue(playerCamera.body);
            }
            catch { }

            // 近视累积逻辑
            if (Plugin.EnableNearsighted.Value && trueRayLength <= CloseRange)
            {
                if (isSleeping) closeTimer = 0f;
                else
                {
                    float requiredTime = lookingAtLight ? LightDegradationTime : NormalDegradationTime;
                    closeTimer += Time.deltaTime;
                    if (closeTimer >= requiredTime)
                    {
                        nearStatus.Value = Mathf.Clamp(nearStatus.Value + Time.deltaTime * DegradationSpeed * Plugin.NearsightednessGainMultiplier.Value, 0f, 2f);
                    }
                }
            }
            else closeTimer = 0f;

            // 夜视累积逻辑
            if (Plugin.EnableNightvision.Value)
            {
                // 计算因近视导致的夜视上限衰减（近视 > 0.7 开始惩罚，到 2.0 时夜视上限降为 0）
                float effectiveNightvisionMax = NightvisionMax;
                if (CurrentNearsightedness > 0.7f)
                {
                    float penalty = Mathf.InverseLerp(0.7f, 2.0f, CurrentNearsightedness);
                    effectiveNightvisionMax = Mathf.Lerp(NightvisionMax, 0f, penalty);
                }

                // 玩家身上没有光源则视为在黑暗中
                bool isInDarkness = playerCamera.body.GetComponent<LightItem>() == null;
                if (isInDarkness)
                {
                    darknessTimer += Time.deltaTime;
                    if (darknessTimer >= 120f)
                    {
                        // 累积夜视值，但不超过受近视影响的新上限
                        nightStatus.Value = Mathf.MoveTowards(nightStatus.Value, effectiveNightvisionMax, NightvisionGainRate * Plugin.NightvisionGainMultiplier.Value * Time.deltaTime);
                    }

                    // 如果因为近视加深导致上限突然降低，当前的夜视值也要随之下降
                    if (nightStatus.Value > effectiveNightvisionMax)
                    {
                        nightStatus.Value = Mathf.MoveTowards(nightStatus.Value, effectiveNightvisionMax, NightvisionLossRate * Time.deltaTime);
                    }
                }
                else
                {
                    // 在有光的地方，夜视值自然下降
                    darknessTimer = 0f;
                    nightStatus.Value = Mathf.MoveTowards(nightStatus.Value, 0f, NightvisionLossRate * Time.deltaTime);
                }
            }

            if (smoothedEndWorldPos == Vector2.zero) smoothedEndWorldPos = targetEndPos;
            smoothedEndWorldPos = Vector2.SmoothDamp(smoothedEndWorldPos, targetEndPos, ref endVelocity, beamLengthSmoothTime);
            RayEndScreenPos = GameCamera.WorldToScreenPoint(new Vector3(smoothedEndWorldPos.x, smoothedEndWorldPos.y, playerPos.z));

            UpdateMoodles();
        }

        private void UpdateMoodles()
        {
            // 更新近视的状态图标
            if (Plugin.EnableNearsighted.Value)
            {
                float n = CurrentNearsightedness;
                if (n > 0.01f)
                {
                    if (n > 0 && n <= 0.33f) MoodleRegistry.AddMoodle(1, Plugin.IconMildMyopia, "轻度近视", "远处的事物有些模糊。", false, false);
                    else if (n > 0.33f && n <= 0.66f) MoodleRegistry.AddMoodle(2, Plugin.IconModerateMyopia, "中度近视", "视野边缘的清晰度在下降。", false, false);
                    else if (n > 0.66f && n <= 1.0f) MoodleRegistry.AddMoodle(4, Plugin.IconSevereMyopia, "重度近视", "不戴眼镜几乎看不清路了。", false, false);
                    else if (n > 1.0f && n <= 1.33f) MoodleRegistry.AddMoodle(6, Plugin.IconMildBlindness, "轻度失明", "视野正在收缩。", false, false);
                    else if (n > 1.33f && n <= 1.66f) MoodleRegistry.AddMoodle(7, Plugin.IconModerateBlindness, "中度失明", "世界只剩模糊的光晕。", false, false);
                    else if (n > 1.66f) MoodleRegistry.AddMoodle(8, Plugin.IconSevereBlindness, "重度失明", "你什么都看不见了。", true, false);
                }
            }

            // 更新夜视的状态图标（属于增益效果）
            if (Plugin.EnableNightvision.Value)
            {
                float nv = CurrentNightvision;
                if (nv > 0.1f)
                {
                    MoodleRegistry.AddMoodle(3, Plugin.IconNightvision, "夜视", "你的眼睛逐渐适应了黑暗。", false, false);
                }
            }
        }
    }
}