using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Nearsighted
{
    /// <summary>
    /// 估计某个世界坐标受到的光照强度。
    /// 1.0 约等于"一盏普通灯近距离直射"，0 表示漆黑。
    /// 覆盖 URP 2D 的 Point / Parametric / Freeform / Sprite 光，Global 光作为环境光叠加。
    /// </summary>
    public static class LightProbe
    {
        private static readonly List<Light2D> cachedLights = new List<Light2D>();
        private static float nextRefreshTime;

        public static float RefreshInterval = 0.5f;          // 光源列表刷新间隔
        public static float RangePadding = 0.5f;             // 半径补偿
        public static float ShapeLightFallbackRadius = 6f;   // 参数化/自由形状光的近似半径

        /// <summary>光照强度达到该值才算"在光里"。游戏的环境光强度是 0 / 0.12 / 0.4 / 0.7。</summary>
        public static float LightThreshold = 0.15f;

        /// <summary>最近一次判定的光照强度（0 起，累加所有光源的贡献）。</summary>
        public static float LastLevel { get; private set; }

        /// <summary>最近一次判定里贡献最大的光源描述，方便调试。</summary>
        public static string LastSource { get; private set; }

        public static bool IsInLight(Vector2 worldPos, Transform excludeRoot,
                                     bool requireLineOfSight = false, int obstacleLayerMask = ~0)
        {
            RefreshCache();

            float level = 0f;
            float bestContribution = 0f;
            string bestSource = null;

            for (int i = 0; i < cachedLights.Count; i++)
            {
                Light2D light = cachedLights[i];
                if (!IsUsable(light, excludeRoot)) continue;

                float contribution;
                if (light.lightType == Light2D.LightType.Global)
                {
                    // 环境光：位置无关，直接按强度叠加
                    contribution = Mathf.Max(0f, light.intensity);
                }
                else
                {
                    contribution = Contribution(light, worldPos);
                    if (contribution <= 0.0001f) continue;
                    if (requireLineOfSight &&
                        !HasLineOfSight(light.transform.position, worldPos, excludeRoot, obstacleLayerMask)) continue;
                }

                level += contribution;
                if (contribution > bestContribution)
                {
                    bestContribution = contribution;
                    bestSource = Describe(light, contribution);
                }
            }

            LastLevel = level;
            LastSource = bestSource;
            return level >= LightThreshold;
        }

        /// <summary>这盏灯在 worldPos 处还剩多少强度（0 表示照不到）。</summary>
        public static float Contribution(Light2D light, Vector2 worldPos)
        {
            if (light == null || !light.isActiveAndEnabled) return 0f;

            Vector2 lightPos = light.transform.position;
            Vector2 toPos = worldPos - lightPos;
            float distance = toPos.magnitude;

            if (light.lightType == Light2D.LightType.Point)
            {
                float outer = light.pointLightOuterRadius + RangePadding;
                if (distance > outer) return 0f;

                float inner = Mathf.Clamp(light.pointLightInnerRadius, 0f, outer);
                float radial = (outer - inner) <= 0.001f
                    ? 1f
                    : Mathf.Clamp01(1f - (distance - inner) / (outer - inner));

                float angular = 1f;
                float outerAngle = light.pointLightOuterAngle;
                if (outerAngle < 359.5f)
                {
                    float halfOuter = outerAngle * 0.5f + 1f;   // 1° 容差
                    float angle = Vector2.Angle(light.transform.up, toPos);
                    if (angle > halfOuter) return 0f;

                    float halfInner = Mathf.Clamp(light.pointLightInnerAngle * 0.5f, 0f, halfOuter);
                    angular = halfInner >= halfOuter
                        ? 1f
                        : Mathf.Clamp01(1f - (angle - halfInner) / (halfOuter - halfInner));
                }

                return Mathf.Max(0f, light.intensity) * radial * angular;
            }

            // 参数化 / 自由形状 / 精灵光：没有可靠的"形状内测试"，按近似半径做线性衰减
            float shapeRadius = GetShapeRadius(light) + RangePadding;
            if (shapeRadius <= 0.001f || distance > shapeRadius) return 0f;
            return Mathf.Max(0f, light.intensity) * Mathf.Clamp01(1f - distance / shapeRadius);
        }

        /// <summary>把周围光源按贡献从大到小列出来，用于调试"为什么我在光里"。</summary>
        public static void DescribeNearbyLights(Vector2 worldPos, float searchRadius, int maxLines, List<string> lines)
        {
            if (lines == null) return;
            lines.Clear();
            RefreshCache();

            var found = new List<KeyValuePair<float, string>>();
            for (int i = 0; i < cachedLights.Count; i++)
            {
                Light2D light = cachedLights[i];
                if (!IsUsable(light, null)) continue;

                float distance = Vector2.Distance(worldPos, light.transform.position);
                if (distance > searchRadius) continue;

                float contribution = light.lightType == Light2D.LightType.Global
                    ? Mathf.Max(0f, light.intensity)
                    : Contribution(light, worldPos);

                float radius = light.lightType == Light2D.LightType.Point
                    ? light.pointLightOuterRadius
                    : GetShapeRadius(light);

                found.Add(new KeyValuePair<float, string>(contribution,
                    ModLocale.Fmt("log.lightLine",
                        light.gameObject.name, light.lightType, light.intensity, radius, distance, contribution)));
            }

            found.Sort((a, b) => b.Key.CompareTo(a.Key));

            int count = maxLines <= 0 ? found.Count : Mathf.Min(maxLines, found.Count);
            for (int i = 0; i < count; i++) lines.Add(found[i].Value);
        }

        private static bool IsUsable(Light2D light, Transform excludeRoot)
        {
            if (light == null) return false;
            if (!light.isActiveAndEnabled) return false;                 // LightItem 会关掉 light.enabled
            if (light.intensity <= 0.001f) return false;
            if (light.GetComponentInParent<FacialExpression>() != null) return false; // 眼部发光不算环境光
            if (excludeRoot != null && light.transform.IsChildOf(excludeRoot)) return false; // 自己身上的灯
            return true;
        }

        private static string Describe(Light2D light, float contribution)
        {
            float radius = light.lightType == Light2D.LightType.Point
                ? light.pointLightOuterRadius
                : GetShapeRadius(light);

            return ModLocale.Fmt("log.lightSource",
                light.gameObject.name, light.lightType, light.intensity, radius, contribution);
        }

        private static float GetShapeRadius(Light2D light)
        {
            if (light.lightType == Light2D.LightType.Sprite)
            {
                SpriteRenderer sr = light.GetComponent<SpriteRenderer>();
                if (sr != null) return sr.bounds.extents.magnitude;
            }
            return ShapeLightFallbackRadius;
        }

        private static bool HasLineOfSight(Vector2 from, Vector2 to, Transform excludeRoot, int mask)
        {
            RaycastHit2D[] hits = Physics2D.LinecastAll(from, to, mask);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i].collider;
                if (c == null || c.isTrigger) continue;
                if (excludeRoot != null && c.transform.IsChildOf(excludeRoot)) continue;
                return false;   // 中间隔着墙
            }
            return true;
        }

        private static void RefreshCache()
        {
            if (Time.time < nextRefreshTime) return;
            nextRefreshTime = Time.time + RefreshInterval;

            cachedLights.Clear();
            Light2D[] all = Object.FindObjectsOfType<Light2D>();
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null) cachedLights.Add(all[i]);
        }
    }
}
