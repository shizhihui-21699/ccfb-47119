namespace GymnasticsDifficulty.Domain;

/// <summary>
/// 单杠动作组别(FIG MAG HB):
/// I 长半径回环与转体、II 腾越/飞行(杠前方/后方脱手)、
/// III 近杠回环(半径不大于肩宽)、IV 下法。
/// </summary>
public enum ElementGroup
{
    /// <summary>组 I:长半径回环与转体。</summary>
    LongSwing = 1,

    /// <summary>组 II:飞行元素(脱手再握)。</summary>
    Flight = 2,

    /// <summary>组 III:近杠回环与飞行。</summary>
    Inbar = 3,

    /// <summary>组 IV:下法。</summary>
    Dismount = 4,
}
