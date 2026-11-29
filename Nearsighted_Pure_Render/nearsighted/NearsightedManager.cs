using UnityEngine;
using System;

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
        public float MaxRayDistance = 30f;
        public float beamLengthSmoothTime = 0.1f;

        public float NightvisionMax = 2.0f;

        public float GlassesBonus = 0f;

        // 直接读取 cfg 中的值
        public float CurrentNearsightedness
        {
            get { return Mathf.Clamp(Plugin.ConfigNearsightedness.Value - GlassesBonus, 0f, 2f); }
        }

        public float CurrentNightvision
        {
            get { return Plugin.ConfigNightvision.Value; }
        }

        private PlayerCamera playerCamera;
        private Vector2 endVelocity = Vector2.zero;
        private Vector2 smoothedEndWorldPos;

        private void Awake() { if (Instance == null) Instance = this; }
        public void Initialize(PlayerCamera pc, Camera c) { playerCamera = pc; GameCamera = c; }

        // 控制台调用：直接修改 cfg，BepInEx 会自动保存到文件
        public void SetPrescription(float value)
        {
            Plugin.ConfigNearsightedness.Value = Mathf.Clamp(value, 0f, 2f);
        }

        public void SetNightvision(float value)
        {
            Plugin.ConfigNightvision.Value = Mathf.Clamp(value, 0f, NightvisionMax);
        }

        private void Update()
        {
            if (playerCamera == null || playerCamera.body == null || GameCamera == null) return;

            // 纯粹计算手电筒/视野射线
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
            float actualRayDist = Mathf.Min(mouseDistance, currentMaxRay);
            Vector2 targetEndPos = playerPos2D + direction * actualRayDist;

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
                    }
                }
                targetEndPos = playerPos2D + direction * minHitDist;
            }

            if (smoothedEndWorldPos == Vector2.zero) smoothedEndWorldPos = targetEndPos;
            smoothedEndWorldPos = Vector2.SmoothDamp(smoothedEndWorldPos, targetEndPos, ref endVelocity, beamLengthSmoothTime);
            RayEndScreenPos = GameCamera.WorldToScreenPoint(new Vector3(smoothedEndWorldPos.x, smoothedEndWorldPos.y, playerPos.z));
        }
    }
}