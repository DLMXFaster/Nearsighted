using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Nearsighted
{
    //假设游戏在Limb类中用 Equip 方法来处理装备
    [HarmonyPatch(typeof(Limb), "Equip")]
    public class Patch_Limb_Equip
    {
        static bool Prefix(Limb __instance, Item item)
        {
            //检查目标槽位是否为眼部或头部
            //这里需要你确认游戏内槽位判断的具体写法，可能是 __instance.name 或 __instance.wearSlot
            bool isHeadSlot = __instance.name.ToLower() == "head" || __instance.name.ToLower() == "eyes";
            if (!isHeadSlot) return true;

            //如果当前穿上的物品就是眼镜，放行（允许戴眼镜）
            if (item.id == "myopia_glasses" || item.id == "advanced_myopia_glasses") return true;

            //检查头部是否已经存在眼镜
            foreach (var child in __instance.GetComponentsInChildren<Item>())
            {
                if (child.id == "myopia_glasses" || child.id == "advanced_myopia_glasses")
                {
                    //阻止装备，并输出自定义提示
                    //你可以替换为你想要的确切文本，或者调用游戏原生的UI提示方法
                    Debug.Log("[Nearsighted] " + ModLocale.Fmt("log.cannotWear", item.fullName));

                    //如果游戏有屏幕内提示方法，可以尝试调用，例如：
                    //PlayerCamera.main.DoAlert($"{item.fullName}无法穿戴在眼镜上", false);

                    return false; //返回false以跳过原装备方法
                }
            }
            return true;
        }
    }

    ///<summary>
    ///玩家进入布娃娃状态时（硬着陆速度超过 2 倍跳跃速度上限 / 1.5 倍基础跳跃速度上限，
    ///或剧痛、冲击等）通知管理器：只有这种落地才结算随身眼镜和镜片的损坏。
    ///</summary>
    [HarmonyPatch(typeof(Body), "Ragdoll")]
    public static class Patch_Body_Ragdoll
    {
        private static void Postfix(Body __instance)
        {
            NearsightedManager.Instance?.OnBodyRagdolled(__instance);
        }
    }

    ///<summary>
    ///玩家打碎原版玻璃方块时会生成 "glassshards"（原版掉落，保持不动）。
    ///这里在它生成之后再按 70% 概率追加一片本模组的玻璃碎片。
    ///</summary>
    [HarmonyPatch(typeof(Utils), "Create", new[] { typeof(string), typeof(Vector2), typeof(float) })]
    public static class Patch_Utils_Create_GlassShards
    {
        private static void Postfix(string id, Vector2 pos)
        {
            if (id != "glassshards") return;
            if (UnityEngine.Random.value >= 0.7f) return;

            NearsightedManager.SpawnGlassShards(pos, 1, 1);
        }
    }

    ///<summary>
    ///玻璃剑的伤害数值很大，游戏在 Body.Attack 里按 atk.damage / 300 给力量经验，一次命中能刷满力量。
    ///这里在 Attack 执行期间标记当前手里拿的是不是玻璃工具，给 Skills.AddExp 的前缀做限制。
    ///</summary>
    [HarmonyPatch(typeof(Body), "Attack")]
    public static class Patch_Body_Attack_GlassToolSkillGuard
    {
        internal static bool GlassToolSwing;

        private static void Prefix(Body __instance)
        {
            GlassToolSwing = false;

            try
            {
                Item item = __instance != null ? __instance.GetItem(__instance.handSlot) : null;
                if (item == null) return;

                GlassToolSwing = item.id == "glass_sword" || item.id == "glass_pickaxe";
            }
            catch { }
        }

        private static void Postfix()
        {
            GlassToolSwing = false;
        }
    }

    ///<summary>
    ///使用玻璃剑/玻璃镐时，每次命中给的力量经验最多 1 点（约等于 300 点伤害的普通武器），
    ///防止高伤害玻璃武器把力量技能直接刷爆。其他来源的经验不受影响。
    ///</summary>
    [HarmonyPatch(typeof(Skills), "AddExp")]
    public static class Patch_Skills_AddExp_GlassToolSkillGuard
    {
        private const float GlassToolMaxXpPerHit = 1f;

        private static void Prefix(int stat, ref float xp)
        {
            if (!Patch_Body_Attack_GlassToolSkillGuard.GlassToolSwing) return;
            if (stat != 0 || xp <= GlassToolMaxXpPerHit) return;

            xp = GlassToolMaxXpPerHit;
        }
    }

    ///<summary>
    ///玻璃工具（玻璃剑/玻璃镐）用坏时，游戏会在 Item.Update 里因 destroyAtZeroCondition 直接销毁物体，
    ///这里在销毁前补掉 1-4 个玻璃碎片，每个物品只结算一次。
    ///</summary>
    [HarmonyPatch(typeof(Item), "Update")]
    public static class Patch_Item_Update_BreakShards
    {
        private static readonly HashSet<int> Spawned = new HashSet<int>();

        private static void Prefix(Item __instance)
        {
            if (__instance == null) return;
            if (__instance.condition > 0f) return;
            if (__instance.Stats == null || !__instance.Stats.destroyAtZeroCondition) return;
            if (!NearsightedManager.FragileItems.ContainsKey(__instance.id)) return;

            try
            {
                WorldGeneration world = WorldGeneration.world;
                if (world == null || !world.worldExists) return;
                if (!world.GetClosestChunkRenderer(world.WorldToBlockPos(__instance.transform.position)).enabled) return;
            }
            catch { return; }

            if (Spawned.Count > 512) Spawned.Clear();
            if (!Spawned.Add(__instance.GetInstanceID())) return;

            NearsightedManager.SpawnGlassShardsFromItem(__instance.transform.position, 1, 4);
        }
    }

    ///<summary>
    ///模组物品配方改为严格按智力等级显示：智力没达到配方要求的 INT 就不出现在制作列表里。
    ///游戏原逻辑是 specialKnown 直接可见，或者 INT 差 3 级就提前可见。
    ///</summary>
    [HarmonyPatch(typeof(Recipe), "get_visible")]
    public static class Patch_Recipe_Visible_ModRecipes
    {
        private static readonly string[] ModRecipeIds =
        {
            "thin_lens", "thick_lens", "myopia_glasses", "advanced_myopia_glasses", "glass_sword", "glass_pickaxe"
        };

        private static void Postfix(Recipe __instance, ref bool __result)
        {
            if (__instance == null || __instance.result == null) return;

            string id = __instance.result.id;
            bool isModRecipe = false;
            for (int i = 0; i < ModRecipeIds.Length; i++)
            {
                if (ModRecipeIds[i] == id) { isModRecipe = true; break; }
            }
            if (!isModRecipe) return;

            PlayerCamera cam = PlayerCamera.main;
            if (cam == null || cam.body == null)
            {
                __result = false;
                return;
            }

            __result = cam.body.skills.INT >= __instance.INT;
        }
    }
}