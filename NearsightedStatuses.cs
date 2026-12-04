using CUCoreLib.Data;

namespace Nearsighted
{
    // 近视度状态类，通过 CUCoreLib 的机制会自动随游戏存档保存
    [StatusOptions(Key = "Beta_v0.7.0_nearsighted_prescription")]
    public sealed class NearsightedStatus : BodyStatus
    {
        public float Value = 0f;
    }

    // 夜视值状态类，同样会自动随游戏存档保存
    [StatusOptions(Key = "Beta_v0.7.0_nearsighted_nightvision")]
    public sealed class NightvisionStatus : BodyStatus
    {
        public float Value = 0f;
    }
}