using CUCoreLib.Data;

namespace Nearsighted
{
    //注意：StatusOptions.Key 是存档里的字段名，统一使用 NearsightedMod_ 前缀，升级版本时不要改，否则老存档的近视/夜视数据会丢失。
    //近视度状态类，通过 CUCoreLib 的机制会自动随游戏存档保存
    [StatusOptions(Key = "NearsightedMod_prescription")]
    public sealed class NearsightedStatus : BodyStatus
    {
        public float Value = 0f;
    }

    //夜视值状态类，同样会自动随游戏存档保存
    [StatusOptions(Key = "NearsightedMod_nightvision")]
    public sealed class NightvisionStatus : BodyStatus
    {
        public float Value = 0f;
    }
}