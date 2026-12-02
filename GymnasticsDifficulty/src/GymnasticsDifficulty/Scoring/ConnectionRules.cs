using GymnasticsDifficulty.Domain;

namespace GymnasticsDifficulty.Scoring;

/// <summary>
/// 直接连接规则。规则只判断两个相邻的已解析元素本身是否构成可加分连接;
/// "必须直接连接(无停顿、无插入元素)"由 <see cref="DifficultyScoreService"/>
/// 在按顺序扫描时保证——遇到停顿或任何中间元素即不会把两端配对送入规则。
/// </summary>
public interface IConnectionRule
{
    /// <param name="first">直接连接中的前一元素。</param>
    /// <param name="second">直接连接中的后一元素。</param>
    /// <param name="value">命中时的连接加分;未命中为 0。</param>
    /// <returns>是否命中。</returns>
    bool TryEvaluate(ElementDefinition first, ElementDefinition second, out decimal value);

    /// <summary>规则说明,写入计分明细。</summary>
    string Description { get; }
}

/// <summary>
/// 单杠飞行元素之间的直接连接:
/// D + D(或更高)记 0.1;D + E(或更高)/ E + D(或更高)记 0.2。
/// </summary>
public sealed class FlightToFlightConnectionRule : IConnectionRule
{
    public string Description => "飞行元素直接连接(D+D=0.1;含E及以上=0.2)";

    public bool TryEvaluate(ElementDefinition first, ElementDefinition second, out decimal value)
    {
        value = 0m;
        if (!first.IsFlight || !second.IsFlight)
            return false;
        if (first.IsDismount || second.IsDismount)
            return false;
        if (first.Difficulty < Difficulty.D || second.Difficulty < Difficulty.D)
            return false;

        value = first.Difficulty >= Difficulty.E || second.Difficulty >= Difficulty.E ? 0.2m : 0.1m;
        return true;
    }
}

/// <summary>
/// 单杠组 III(近杠)元素直接连接飞行元素:
/// D + D(或更高)记 0.1;D + E(或更高)记 0.2。
/// </summary>
public sealed class InbarToFlightConnectionRule : IConnectionRule
{
    public string Description => "组III元素直接连接飞行元素(D+D=0.1;D+E及以上=0.2)";

    public bool TryEvaluate(ElementDefinition first, ElementDefinition second, out decimal value)
    {
        value = 0m;
        if (first.Group != ElementGroup.Inbar || !second.IsFlight)
            return false;
        if (first.IsDismount || second.IsDismount)
            return false;
        if (first.Difficulty < Difficulty.D || second.Difficulty < Difficulty.D)
            return false;

        value = second.Difficulty >= Difficulty.E ? 0.2m : 0.1m;
        return true;
    }
}
