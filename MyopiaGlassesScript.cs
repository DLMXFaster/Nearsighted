using UnityEngine;
using CUCoreLib;

namespace Nearsighted
{
    public class MyopiaGlassesScript : MonoBehaviour
    {
        private Item item;
        private bool isCurrentlyWorn = false;
        private float prescriptionBonus = 0.5f; //默认减免值

        private void Awake()
        {
            item = GetComponent<Item>();

            //根据物品 ID 判断是哪副眼镜，设定不同的减免值
            if (item != null)
            {
                if (item.id == "advanced_myopia_glasses")
                {
                    prescriptionBonus = 1.0f; //好一点的眼镜，减免 1.0
                }
                else
                {
                    prescriptionBonus = 0.5f; //差一点的眼镜，减免 0.5
                }
            }
        }

        private void Update()
        {
            if (item == null || NearsightedManager.Instance == null) return;

            //通过判断物体的父节点是否存在 Limb（肢体）组件，来确认是否被玩家穿戴
            bool isWorn = item.transform.parent != null && item.transform.parent.GetComponent<Limb>() != null;

            if (isWorn && !isCurrentlyWorn)
            {
                //刚戴上眼镜，给予近视减免加成
                isCurrentlyWorn = true;
                NearsightedManager.Instance.GlassesBonus = prescriptionBonus;
                Plugin.Log?.LogInfo("[Nearsighted] " + ModLocale.Fmt("log.glasses.on", ModLocale.Tr("item." + item.id + ".name"), prescriptionBonus));
            }
            else if (!isWorn && isCurrentlyWorn)
            {
                //刚摘下眼镜，移除近视减免加成
                isCurrentlyWorn = false;
                NearsightedManager.Instance.GlassesBonus = 0f;
                Plugin.Log?.LogInfo("[Nearsighted] " + ModLocale.Fmt("log.glasses.off", ModLocale.Tr("item." + item.id + ".name")));
            }
        }

        private void OnDestroy()
        {
            //物品被销毁或丢弃时，确保清除加成
            if (isCurrentlyWorn && NearsightedManager.Instance != null)
            {
                NearsightedManager.Instance.GlassesBonus = 0f;
            }
        }
    }
}