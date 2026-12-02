namespace GymnasticsDifficulty.Domain;

/// <summary>
/// 难度表中的一个元素定义。难度表数据见 Data/horizontal-bar-elements.json。
/// </summary>
/// <param name="Code">元素编号(演示用编号,正式环境可替换为 FIG 表编号)。</param>
/// <param name="Name">元素名称。</param>
/// <param name="Group">动作组别。</param>
/// <param name="Difficulty">难度等级。</param>
/// <param name="IsFlight">是否为脱手飞行元素(连接价值规则使用)。</param>
/// <param name="IsDismount">是否为下法。</param>
public sealed record ElementDefinition(
    string Code,
    string Name,
    ElementGroup Group,
    Difficulty Difficulty,
    bool IsFlight,
    bool IsDismount)
{
    /// <summary>难度价值分值,如 D 级元素为 0.4。</summary>
    public decimal DifficultyValue => Difficulty.Value();
}
