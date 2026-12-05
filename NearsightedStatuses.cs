using CUCoreLib.Data;

namespace Nearsighted
{
    // 注意：StatusOptions.Key 是存档里的字段名，升级版本时不要改，否则老存档的近视/夜视数据会丢失。
    // 近视度状态类，通过 CUCoreLib 的机制会自动随游戏存档保存
    [StatusOptions(Key = "Beta_v0.7.1_nearsighted_prescription")]
    public sealed class NearsightedStatus : BodyStatus
    {
        public float Value = 0f;
    }

    // 夜视值状态类，同样会自动随游戏存档保存
    [StatusOptions(Key = "Beta_v0.7.1_nearsighted_nightvision")]
    public sealed class NightvisionStatus : BodyStatus
    {
        public float Value = 0f;
    }
}