using CUCoreLib.Data;

namespace Nearsighted
{
    // 近视度状态类，通过 CUCoreLib 的机制会自动随游戏存档保存
    [StatusOptions(Key = "com.DLMXFaster.nearsighted.prescription")]
    public sealed class NearsightedStatus : BodyStatus
    {
        public float Value = 0f;
    }

    // 夜视值状态类，同样会自动随游戏存档保存
    [StatusOptions(Key = "com.DLMXFaster.nearsighted.nightvision")]
    public sealed class NightvisionStatus : BodyStatus
    {
        public float Value = 0f;
    }
}