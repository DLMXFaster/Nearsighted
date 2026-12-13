using UnityEngine;
using CUCoreLib.Registries;
using CUCoreLib.Networking;
using Newtonsoft.Json.Linq;
using System.Reflection;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;
using CUCoreLib.Helpers;
using System.Linq;

namespace Nearsighted
{
    public class NearsightedManager : MonoBehaviour
    {
        ///<summary>联机频道：客户端请求主机生成玻璃碎片。</summary>
        internal const string ShardSpawnChannel = "nearsighted.shards";

        public string[] GlowThings = { "headlamp", "flashlight", "emergencylight", "makeshiftheadlamp", "lightbulb", "light", "lantern", "torch", "campfire", "glowplant", "glowplantfruit", "glowshroom", "mushroomtree", "roselight", "sandrose", "emissivecrystal", "emissivecrystalshard", "oxygencrystal", "crystallinehollow", "lumalgae", "dropcapsule", "minifleshrebuilder", "bioluminescentsight", };

        public static NearsightedManager Instance { get; private set; }
        public float CurrentMaxRayDistance { get; private set; }

        public Vector2 PlayerScreenPos { get; private set; }
        public Vector2 PlayerWorldPos { get; private set; }
        public Vector2 RayEndScreenPos { get; private set; }
        public Camera GameCamera { get; private set; }

        [Header("视野基础设置")]
        public float PlayerRadiusWorld = 3f;
        public float CloseRange = 10f;
        public float MaxRayDistance = 30f;

        [Header("近视系统设置")]
        public float NormalDegradationTime = 300f;
        public float LightDegradationTime = 120f;
        public float DegradationSpeed = 0.01f;
        private float closeTimer = 0f;

        [Header("夜视系统设置")]
        public float NightvisionMax = 2.0f;
        public float NightvisionGainRate = 0.01f;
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

        [Header("光照感知设置")]
        public float LightRangePadding = 0.5f;
        public float LightCacheInterval = 0.5f;
        public bool RequireLightLineOfSight = false;
        public LayerMask LightObstacleMask = ~0;
        public bool CountBloomAsLight = false;
        public float GlowProximityRadius = 8f;

        [Header("光照判定")]
        [Tooltip("光源打到玩家身上的强度总和达到这个值才算“在光里”。游戏的环境光强度是 0 / 0.12 / 0.4 / 0.7。")]
        public float MinLightLevel = 0.15f;

        [Header("眼镜易碎")]
        [Tooltip("摔落多少格后开始损坏眼镜/镜片（只有触发布娃娃的落地才结算）")]
        public float GlassesBreakFallDistance = 5f;

        [Tooltip("摔到多少格时眼镜直接碎掉")]
        public float GlassesMaxFallDistance = 10f;

        [Tooltip("起步掉多少耐久（0.5 = 50%）")]
        public float GlassesMinDamage = 0.5f;

        [Tooltip("最高掉多少耐久（1 = 100%）")]
        public float GlassesMaxDamage = 1f;

        private bool fallInitialized;
        private bool wasGrounded = true;
        private float fallStartY;
        private float fallAirTime;
        private float fallGraceTimer = 2f;
        private float lastRagdollDamageTime = -999f;

        //丢出去/掉落在世界里的易碎物品的下落追踪
        private sealed class ItemFallState
        {
            public float PeakY;
            public bool Falling;
        }

        private readonly Dictionary<int, ItemFallState> itemFallStates = new Dictionary<int, ItemFallState>();
        private float nextItemScan;

        private readonly HashSet<string> glowNames = new HashSet<string>();
        private bool cachedNearGlow;
        private float glowCheckTimer;
        private bool lastIsInLight;
        private float lightDumpTimer = 3f;
        private bool lightDumpDone;
        private int lastMyopiaStage = -1;
        private bool nightvisionStateInitialized;
        private bool lastNightvisionOn;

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

        ///<summary>联机时 MultiplayerApi 解析出的本地玩家身体；单机下等于 playerCamera.body。</summary>
        public Body LocalBody { get; private set; }

        [Header("Focus Feel Settings")]
        public float beamLengthSmoothTime = 0.1f;

        private void Awake() 
        { 
            if (Instance == null) Instance = this;
            for (int i = 0; i < GlowThings.Length; i++) glowNames.Add(NormalizeName(GlowThings[i]));
            if (Plugin.Cfg_MinLightLevel > 0f) MinLightLevel = Plugin.Cfg_MinLightLevel; 
            if (Plugin.Cfg_GlassesBreakFallDistance > 0f) GlassesBreakFallDistance = Plugin.Cfg_GlassesBreakFallDistance;
            if (Plugin.Cfg_GlassesMaxFallDistance > 0f) GlassesMaxFallDistance = Plugin.Cfg_GlassesMaxFallDistance;
            if (Plugin.Cfg_ClearRadius > 0f) PlayerRadiusWorld = Plugin.Cfg_ClearRadius;
        }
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
                Plugin.Log.LogInfo("[Nearsighted] " + Loc("log.dazeTriggered", dazeTotalDuration));
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Nearsighted] " + Loc("log.dazeRagdollFailed", e.Message));
            }
        }

        private void Update()
        {
            if (playerCamera == null || playerCamera.body == null || GameCamera == null) return;

            LocalBody = ResolveLocalBody();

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

            ModLocale.Tick();

            Vector3 playerPos = playerCamera.body.gameObject.transform.position;
            PlayerScreenPos = GameCamera.WorldToScreenPoint(playerPos);

            Vector3 mouseScreen = Input.mousePosition;
            mouseScreen.z = Mathf.Abs(GameCamera.transform.position.z);
            Vector3 mouseWorld = GameCamera.ScreenToWorldPoint(mouseScreen);

            Vector2 playerPos2D = new Vector2(playerPos.x, playerPos.y);
            PlayerWorldPos = playerPos2D;

            LightProbe.RefreshInterval = LightCacheInterval;
            LightProbe.RangePadding = LightRangePadding;
            LightProbe.LightThreshold = MinLightLevel;

            bool isInLight = LightProbe.IsInLight(playerPos2D, playerCamera.body.transform,
                                                 RequireLightLineOfSight, LightObstacleMask);
            if (!isInLight && CountBloomAsLight && CheckNearGlow(playerPos2D)) isInLight = true;

            //调试日志：状态翻转时打一条，带上光照强度和主要光源，验证完可删
            if (isInLight != lastIsInLight)
            {
                lastIsInLight = isInLight;
                Plugin.Log.LogInfo("[Nearsighted] " + Loc("log.isInLight", isInLight, LightProbe.LastLevel,
                    LightProbe.LastSource ?? ModLocale.Tr("console.none")));
            }

            //启动 3 秒后做一次光源普查，确认到底是谁在“照亮”玩家
            if (!lightDumpDone)
            {
                lightDumpTimer -= Time.deltaTime;
                if (lightDumpTimer <= 0f)
                {
                    lightDumpDone = true;
                    var dump = new List<string>();
                    LightProbe.DescribeNearbyLights(playerPos2D, 60f, 15, dump);
                    Plugin.Log.LogInfo("[Nearsighted] " + Loc("log.lightDumpHeader", LightProbe.LastLevel, MinLightLevel, dump.Count));
                    for (int i = 0; i < dump.Count; i++) Plugin.Log.LogInfo("    " + dump[i]);
                }
            }

            TrackFalls();
            TrackFragileItemFalls();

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

            //视线长度只被“最大可视距离”限制，不再乘近视系数：
            //近视只该影响“看得清多远”的画面效果，不该影响“是否在看近处”的判定，
            //否则近视越深 currentMaxRay 越短 → 判定距离恒为 0 → 无论看哪都在涨近视。
            float focusDist = Mathf.Min(mouseDistance, MaxRayDistance);
            float focusRayLength = focusDist;

            if (focusDist > 0.2f)
            {
                Vector2 rayStart = playerPos2D + direction * 0.2f;
                RaycastHit2D[] hits = Physics2D.RaycastAll(rayStart, direction, focusDist - 0.2f);
                float minHitDist = focusDist;

                foreach (var hit in hits)
                {
                    if (!hit.collider.transform.IsChildOf(playerCamera.body.transform) && !hit.collider.isTrigger)
                    {
                        minHitDist = Mathf.Min(minHitDist, hit.distance + 0.2f);

                        if (hit.collider.GetComponentInParent<LightItem>() != null || IsGlowCollider(hit.collider))
                        {
                            lookingAtLight = true;
                        }
                    }
                }

                focusRayLength = minHitDist;
                //光柱显示仍然按近视后的可视距离截断
                targetEndPos = playerPos2D + direction * Mathf.Min(minHitDist, currentMaxRay);
            }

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
                if (focusRayLength <= CloseRange * Plugin.Cfg_CloseRange)
                {
                    if (isSleeping) closeTimer = 0f;
                    else
                    {
                        float requiredTime = ((lookingAtLight || isInLight) ? LightDegradationTime : NormalDegradationTime) * Plugin.Cfg_MyopiaTimeMult;
                        closeTimer += Time.deltaTime;
                        if (closeTimer >= requiredTime)
                        {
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
                bool playerHasLight = HasUsableLight(LocalBody ?? playerCamera.body);

                bool isInDarkness = !isInLight && !playerHasLight;

                float effectiveNightvisionMax = NightvisionMax;
                if (CurrentNearsightedness > 1.0f)
                {
                    float penalty = Mathf.InverseLerp(1.0f, 2.0f, CurrentNearsightedness);
                    effectiveNightvisionMax = Mathf.Lerp(NightvisionMax, 0f, penalty);
                }

                if (isInDarkness)
                {
                    darknessTimer += Time.deltaTime;
                    if (darknessTimer >= 120f * Plugin.Cfg_NightTimeMult)
                    {
                        nightStatus.Value = Mathf.MoveTowards(nightStatus.Value, effectiveNightvisionMax, NightvisionGainRate * Plugin.Cfg_NightGainMult * Time.deltaTime);
                    }

                    if (nightStatus.Value > effectiveNightvisionMax)
                    {
                        nightStatus.Value = Mathf.MoveTowards(nightStatus.Value, effectiveNightvisionMax, NightvisionLossRate * Time.deltaTime);
                    }
                }
                else
                {
                    //看到光或带着光，夜视值迅速下降
                    darknessTimer = 0f;
                    nightStatus.Value = Mathf.MoveTowards(nightStatus.Value, 0f, NightvisionLossRate * Time.deltaTime);
                }
            }

            if (smoothedEndWorldPos == Vector2.zero) smoothedEndWorldPos = targetEndPos;
            smoothedEndWorldPos = Vector2.SmoothDamp(smoothedEndWorldPos, targetEndPos, ref endVelocity, beamLengthSmoothTime);
            RayEndScreenPos = GameCamera.WorldToScreenPoint(new Vector3(smoothedEndWorldPos.x, smoothedEndWorldPos.y, playerPos.z));

            UpdateMoodles();
        }

        ///<summary>判断某个身体是不是本地玩家（联机时用来忽略其他玩家的物品）。</summary>
        public bool IsLocalBody(Body body)
        {
            if (body == null) return false;

            Body local = LocalBody != null ? LocalBody : (playerCamera != null ? playerCamera.body : null);
            return body == local;
        }

        ///<summary>优先用 MultiplayerApi 的本地玩家身体（联机时更可靠），否则用相机身体。</summary>
        private Body ResolveLocalBody()
        {
            if (Plugin.Cfg_MultiplayerSupport && Plugin.Cfg_PreferLocalBody)
            {
                try
                {
                    if (MultiplayerApi.IsRunning && MultiplayerApi.TryGetLocalBody(out var mpBody) && mpBody != null)
                        return mpBody;
                }
                catch { }
            }

            return playerCamera.body;
        }

        ///<summary>跟踪玩家自己的下落高度，只在触发布娃娃时结算（由 Ragdoll 补丁回调）。</summary>
        private void TrackFalls()
        {
            Body body = LocalBody ?? playerCamera.body;
            if (body == null) return;

            if (!fallInitialized)
            {
                fallInitialized = true;
                wasGrounded = body.grounded;
                fallGraceTimer = 2f;
            }

            if (fallGraceTimer > 0f) fallGraceTimer -= Time.deltaTime;

            bool grounded = body.grounded;
            float y = body.transform.position.y;

            if (!grounded)
            {
                if (wasGrounded) fallAirTime = 0f;
                fallAirTime += Time.deltaTime;
            }
            else
            {
                fallStartY = y;   //站着的时候持续记录地面高度
            }

            wasGrounded = grounded;
        }

        ///<summary>
        ///游戏判定“摔得太狠”而让玩家进入布娃娃状态时调用（Harmony 补丁）。
        ///只有这种情况才结算随身眼镜/镜片的损坏。
        ///</summary>
        public void OnBodyRagdolled(Body body)
        {
            if (playerCamera == null || body == null || body != (LocalBody ?? playerCamera.body)) return;
            if (!fallInitialized || fallGraceTimer > 0f) return;
            if (fallAirTime < 0.2f) return;
            if (body.currentClimbable != null) return;      //爬梯子下来不算
            if (Time.time - lastRagdollDamageTime < 3f) return;  //同一次布娃娃翻滚不重复结算

            float fallHeight = fallStartY - body.transform.position.y;
            if (fallHeight < GlassesBreakFallDistance) return;

            lastRagdollDamageTime = Time.time;
            fallStartY = body.transform.position.y;
            fallAirTime = 0f;

            DamageCarriedFragileItems(fallHeight);
        }

        ///<summary>易碎物品的“脆度”倍率：数字越大，同样高度掉得越多（越差的越容易碎）。</summary>
        private static readonly Dictionary<string, float> FragileItems = new Dictionary<string, float>
        {
            { "myopia_glasses", 1.25f },            //差一点的眼镜
            { "advanced_myopia_glasses", 0.75f },   //好一点的眼镜
            { "thin_lens", 1.3f },                  //薄的镜片
            { "thick_lens", 0.85f },                //厚的镜片
            { "glass_sword", 0.25f }                //玻璃剑：比高级眼镜耐摔 3 倍（0.75 / 3）
        };

        ///<summary>调试用：直接按指定高度结算一次，控制台 nearsighted falldmg 5 就能触发。</summary>
        public void SimulateFall(float fallHeight)
        {
            DamageCarriedFragileItems(fallHeight);
        }

        private void DamageCarriedFragileItems(float fallHeight)
        {
            Body localBody = LocalBody ?? playerCamera.body;
            if (localBody == null) return;

            int height = Mathf.RoundToInt(fallHeight);
            int damaged = 0;

            foreach (var item in localBody.GetComponentsInChildren<Item>(true))
            {
                if (item == null) continue;
                if (ApplyFragileDamage(item, fallHeight)) damaged++;
            }

            if (damaged == 0)
                Plugin.Log.LogInfo(Loc("fragile.fall.none", height));
        }

        ///<summary>联机时默认只让主机生成碎片，避免每个客户端各刷一份。</summary>
        private static bool CanSpawnShards()
        {
            if (!Plugin.Cfg_MultiplayerSupport || !Plugin.Cfg_HostOnlyShards) return true;

            try
            {
                if (!MultiplayerApi.IsRunning) return true;
                return MultiplayerApi.IsServer || !MultiplayerApi.IsClient;
            }
            catch { return true; }
        }

        ///<summary>联机但只是客户端（不是主机）。</summary>
        private static bool IsPureClient()
        {
            try
            {
                return Plugin.Cfg_MultiplayerSupport && MultiplayerApi.IsRunning &&
                       MultiplayerApi.IsClient && !MultiplayerApi.IsServer;
            }
            catch { return false; }
        }

        ///<summary>打碎原版玻璃方块时用：只由主机生成，避免重复。</summary>
        public static void SpawnGlassShards(Vector2 pos, int minCount, int maxCount)
        {
            if (!CanSpawnShards()) return;

            SpawnShardsLocal(pos, minCount, maxCount);
        }

        ///<summary>本地玩家的玻璃制品碎了：客户端请主机代生成，主机直接生成。</summary>
        public static void SpawnGlassShardsFromItem(Vector2 pos, int minCount, int maxCount)
        {
            if (IsPureClient())
            {
                try
                {
                    MultiplayerApi.SendToServer(ShardSpawnChannel, new JObject
                    {
                        ["x"] = pos.x,
                        ["y"] = pos.y,
                        ["min"] = minCount,
                        ["max"] = maxCount
                    });
                }
                catch { }
                return;
            }

            SpawnShardsLocal(pos, minCount, maxCount);
        }

        ///<summary>主机侧真正生成碎片。</summary>
        public static void SpawnShardsLocal(Vector2 pos, int minCount, int maxCount)
        {
            int min = Mathf.Max(1, minCount);
            int max = Mathf.Max(min, maxCount);
            int count = UnityEngine.Random.Range(min, max + 1);

            for (int i = 0; i < count; i++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * 0.35f;
                try
                {
                    GameObject shard = Utils.Create("glass_shard", pos + offset, 0f);
                    RegisterSpawnedItem(shard);
                }
                catch (Exception e) { Plugin.Log?.LogWarning("[Nearsighted] " + ModLocale.Fmt("log.shardSpawnFailed", e.Message)); }
            }
        }

        ///<summary>联机时把主机生成的物品登记到网络对象表，否则其他玩家看不到。</summary>
        private static void RegisterSpawnedItem(GameObject obj)
        {
            if (obj == null || !Plugin.Cfg_MultiplayerSupport) return;

            try
            {
                if (!MultiplayerApi.IsAvailable || !MultiplayerApi.IsServer) return;

                var registryType = MultiplayerApi.ResolveKrokMpType("NetObjectRegistry");
                if (registryType == null) return;

                var method = MultiplayerApi.FindKrokMpMethod(registryType, "Server_EnsureItemIsNetworkRegistered", new[] { typeof(GameObject) })
                             ?? MultiplayerApi.FindKrokMpMethod(registryType, "Server_EnsureItemNetworkRegistered", new[] { typeof(GameObject) });
                method?.Invoke(null, new object[] { obj });
            }
            catch { }
        }

        ///<summary>对单个易碎物品结算一次摔落损耗；返回是否真的扣了耐久。</summary>
        private bool ApplyFragileDamage(Item item, float fallHeight)
        {
            if (item == null) return false;

            float fragility;
            if (!FragileItems.TryGetValue(item.id, out fragility)) return false;
            if (item.condition <= 0f) return false;

            float maxDistance = Mathf.Max(GlassesMaxFallDistance, GlassesBreakFallDistance + 0.01f);
            float t = Mathf.InverseLerp(GlassesBreakFallDistance, maxDistance, fallHeight);
            float baseLoss = Mathf.Lerp(GlassesMinDamage, GlassesMaxDamage, t);
            if (baseLoss <= 0f) return false;

            float before = item.condition;
            float loss = Mathf.Clamp01(baseLoss * fragility);
            item.condition = Mathf.Max(0f, before - loss);

            //碎掉时必掉玻璃碎片，最多 4 个
            if (before > 0f && item.condition <= 0f) SpawnGlassShardsFromItem(item.transform.position, 1, 4);

            int height = Mathf.RoundToInt(fallHeight);
            string itemName = Loc("item." + item.id + ".name");
            if (item.condition <= 0f)
                Plugin.Log.LogInfo(Loc("fragile.fall.broken", itemName, height));
            else
                Plugin.Log.LogInfo(Loc("fragile.fall.damaged", itemName, height, Mathf.RoundToInt(item.condition * 100f)));

            return true;
        }

        ///<summary>联机时世界物品的摔落损耗只由主机结算，避免各端耐久不一致。</summary>
        private static bool CanModifyWorldItems()
        {
            if (!Plugin.Cfg_MultiplayerSupport || !Plugin.Cfg_HostOnlyWorldItems) return true;

            try
            {
                if (!MultiplayerApi.IsRunning) return true;
                return MultiplayerApi.IsServer || !MultiplayerApi.IsClient;
            }
            catch { return true; }
        }

        ///<summary>世界里的易碎物品（丢出去、掉落、被弹飞的）也会摔坏。</summary>
        private void TrackFragileItemFalls()
        {
            if (!CanModifyWorldItems()) return;

            if (Time.unscaledTime < nextItemScan) return;
            nextItemScan = Time.unscaledTime + 0.05f;

            var all = Item.allItems;
            if (all == null || all.Count == 0) return;

            for (int i = 0; i < all.Count; i++)
            {
                Item item = all[i];
                if (item == null) continue;

                int id = item.GetInstanceID();

                if (!FragileItems.ContainsKey(item.id) || item.condition <= 0f ||
                    item.transform.parent != null)
                {
                    itemFallStates.Remove(id);   //被拿起来/装进容器就不再追踪
                    continue;
                }

                Rigidbody2D rb = item.rb;
                if (rb == null || !rb.simulated) continue;

                ItemFallState state;
                if (!itemFallStates.TryGetValue(id, out state))
                {
                    state = new ItemFallState { PeakY = item.transform.position.y };
                    itemFallStates[id] = state;
                }

                float y = item.transform.position.y;
                float vy = rb.velocity.y;

                if (state.Falling)
                {
                    if (vy > -0.5f)   //落地
                    {
                        float drop = state.PeakY - y;
                        state.Falling = false;
                        state.PeakY = y;
                        if (drop >= GlassesBreakFallDistance) ApplyFragileDamage(item, drop);
                    }
                }
                else
                {
                    if (vy < -2f) state.Falling = true;
                    else if (vy > -0.2f && y > state.PeakY) state.PeakY = y;
                }
            }
        }

        ///<summary>先取本地化文本再 Format，语言文件写坏了也不会每帧抛异常。</summary>
        private static string Loc(string key, params object[] args)
        {
            string pattern = ModLocale.Tr(key);
            if (args == null || args.Length == 0) return pattern;

            try { return string.Format(pattern, args); }
            catch { return pattern; }
        }

        ///<summary>玩家身上/手里是否有真正点亮着的灯（有电池、不在容器里、Light2D 处于开启状态）。</summary>
        private static bool HasUsableLight(Body body)
        {
            foreach (var li in body.GetComponentsInChildren<LightItem>(true))
            {
                if (li == null || !li.shouldEnable || li.inContainer) continue;
                Light2D l = li.light != null ? li.light : li.GetComponentInChildren<Light2D>(true);
                if (l != null && l.isActiveAndEnabled && l.intensity > 0.001f) return true;
            }
            return false;
        }

        ///<summary>这个碰撞体是否属于“发光物体”：优先 LightItem，其次按 Item.id / 物体名兜底。</summary>
        private bool IsGlowCollider(Collider2D c)
        {
            if (c == null) return false;

            if (c.GetComponentInParent<LightItem>() != null) return true;

            Item item = c.GetComponentInParent<Item>();
            if (item != null && glowNames.Contains(NormalizeName(item.id))) return true;

            if (glowNames.Contains(NormalizeName(c.name))) return true;

            return c.transform.parent != null && glowNames.Contains(NormalizeName(c.transform.parent.name));
        }

        ///<summary>Bloom 类（没有 Light2D）发光物体的近距离兜底判定，0.5 秒缓存一次。</summary>
        private bool CheckNearGlow(Vector2 pos)
        {
            glowCheckTimer -= Time.deltaTime;
            if (glowCheckTimer > 0f) return cachedNearGlow;
            glowCheckTimer = 0.5f;

            cachedNearGlow = false;
            Collider2D[] hits = Physics2D.OverlapCircleAll(pos, GlowProximityRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i];
                if (c == null || c.transform.IsChildOf((LocalBody ?? playerCamera.body).transform)) continue;
                if (IsGlowCollider(c)) { cachedNearGlow = true; break; }
            }
            return cachedNearGlow;
        }

        ///<summary>把 "Flashlight (Clone)" 之类的实例名归一化成小写裸名。</summary>
        private static string NormalizeName(string n)
        {
            if (string.IsNullOrEmpty(n)) return string.Empty;
            n = n.Trim().ToLowerInvariant();
            if (n.EndsWith("(clone)")) n = n.Substring(0, n.Length - 7).Trim();
            int idx = n.IndexOf(" (", StringComparison.Ordinal);
            if (idx > 0) n = n.Substring(0, idx).Trim();
            return n;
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
            LogVisionStageChanges();

            if (Plugin.Cfg_EnableNearsighted)
            {
                float n = CurrentNearsightedness;
                if (n > 0.01f)
                {
                    if (n > 0 && n <= 0.33f)
                        MoodleRegistry.AddMoodle(1, Plugin.IconMyopia, Loc("moodle.myopia.1.name"), Loc("moodle.myopia.1.desc", Mathf.RoundToInt(n * 100)), false, true, true, "nearsighted.myopia");
                    else if (n > 0.33f && n <= 0.66f)
                        MoodleRegistry.AddMoodle(2, Plugin.IconMyopia, Loc("moodle.myopia.2.name"), Loc("moodle.myopia.2.desc", Mathf.RoundToInt(n * 100)), false, true, true, "nearsighted.myopia");
                    else if (n > 0.66f && n <= 1.0f)
                        MoodleRegistry.AddMoodle(3, Plugin.IconMyopia, Loc("moodle.myopia.3.name"), Loc("moodle.myopia.3.desc", Mathf.RoundToInt(n * 100)), false, true, true, "nearsighted.myopia");
                    else if (n > 1.0f && n <= 1.33f)
                        MoodleRegistry.AddMoodle(2, Plugin.IconBlindness, Loc("moodle.blind.1.name"), Loc("moodle.blind.1.desc", Mathf.RoundToInt((n - 1) * 100)), false, true, true, "nearsighted.blind");
                    else if (n > 1.33f && n <= 1.66f)
                        MoodleRegistry.AddMoodle(3, Plugin.IconBlindness, Loc("moodle.blind.2.name"), Loc("moodle.blind.2.desc", Mathf.RoundToInt((n - 1) * 100)), false, true, true, "nearsighted.blind");
                    else if (n > 1.66f)
                        MoodleRegistry.AddMoodle(3, Plugin.IconBlindness, Loc("moodle.blind.3.name"), Loc("moodle.blind.3.desc", Mathf.RoundToInt((n - 1) * 100)), true, true, true, "nearsighted.blind");
                }
            }

            if (Plugin.Cfg_EnableNightvision)
            {
                float nv = CurrentNightvision;
                if (nv > 0.1f)
                {
                    MoodleRegistry.AddMoodle(8, Plugin.IconNightvision, Loc("moodle.nightvision.name"), Loc("moodle.nightvision.desc", Mathf.RoundToInt(nv * 50)), false, false, true, "nearsighted.nightvision");
                }
            }
        }

        ///<summary>近视/夜视阶段发生变化时写一条日志，对应 moodle 的出现与消失。</summary>
        private void LogVisionStageChanges()
        {
            float n = CurrentNearsightedness;
            int stage = GetMyopiaStage(n);

            if (lastMyopiaStage < 0) lastMyopiaStage = stage;
            else if (stage != lastMyopiaStage)
            {
                lastMyopiaStage = stage;
                if (stage <= 0) Plugin.Log.LogInfo("[Nearsighted] " + Loc("log.moodle.none", n));
                else Plugin.Log.LogInfo("[Nearsighted] " + Loc("log.moodle.myopia", n, Loc(GetMyopiaStageKey(stage))));
            }

            bool nightvisionOn = CurrentNightvision > 0.1f;
            if (!nightvisionStateInitialized)
            {
                nightvisionStateInitialized = true;
                lastNightvisionOn = nightvisionOn;
            }
            else if (nightvisionOn != lastNightvisionOn)
            {
                lastNightvisionOn = nightvisionOn;
                Plugin.Log.LogInfo("[Nearsighted] " + Loc(nightvisionOn ? "log.moodle.nightvision" : "log.moodle.nightvisionOff", CurrentNightvision));
            }
        }

        ///<summary>0=正常，1-3=轻/中/重度近视，4-6=轻/中/重度失明。</summary>
        private static int GetMyopiaStage(float n)
        {
            if (n > 1.66f) return 6;
            if (n > 1.33f) return 5;
            if (n > 1.0f) return 4;
            if (n > 0.66f) return 3;
            if (n > 0.33f) return 2;
            if (n > 0.01f) return 1;
            return 0;
        }

        private static string GetMyopiaStageKey(int stage)
        {
            switch (stage)
            {
                case 1: return "moodle.myopia.1.name";
                case 2: return "moodle.myopia.2.name";
                case 3: return "moodle.myopia.3.name";
                case 4: return "moodle.blind.1.name";
                case 5: return "moodle.blind.2.name";
                default: return "moodle.blind.3.name";
            }
        }
    }
}