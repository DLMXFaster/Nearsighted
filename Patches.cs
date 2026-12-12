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
}