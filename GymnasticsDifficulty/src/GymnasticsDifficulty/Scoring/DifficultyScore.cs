using GymnasticsDifficulty.Domain;

namespace GymnasticsDifficulty.Scoring;

/// <summary>
/// 计入难度价值的元素(7 个最高难度不重复元素 + 下法)。
/// </summary>
/// <param name="Ordinal">成套中的录入顺序(从 1 开始)。</param>
/// <param name="Code">元素编号。</param>
/// <param name="Name">元素名称。</param>
/// <param name="Group">动作组别。</param>
/// <param name="DifficultyCode">难度等级字母(A–I)。</param>
/// <param name="DifficultyValue">难度价值分值。</param>
/// <param name="IsDismount">是否为下法。</param>
public sealed record CountedElement(
    int Ordinal,
    string Code,
    string Name,
    ElementGroup Group,
    string DifficultyCode,
    decimal DifficultyValue,
    bool IsDismount);

/// <summary>
/// 一条直接连接产生的连接价值。
/// </summary>
/// <param name="FromOrdinal">连接中前一元素的顺序号。</param>
/// <param name="FromCode">前一元素编号。</param>
/// <param name="ToOrdinal">后一元素的顺序号。</param>
/// <param name="ToCode">后一元素编号。</param>
/// <param name="Value">连接加分。</param>
/// <param name="Rule">命中的连接规则说明。</param>
public sealed record ConnectionAward(
    int FromOrdinal,
    string FromCode,
    int ToOrdinal,
    string ToCode,
    decimal Value,
    string Rule);

/// <summary>
/// 一个动作组别的组别要求达成情况。
/// </summary>
/// <param name="Group">动作组别。</param>
/// <param name="Satisfied">是否至少包含一个该组元素(按下法定义,IV 组需要下法)。</param>
/// <param name="Value">该组贡献的组别分(满足 0.5,缺失 0)。</param>
/// <param name="Penalty">缺失该组扣除的组别分(缺失 0.5,满足 0)。</param>
public sealed record GroupRequirement(ElementGroup Group, bool Satisfied, decimal Value, decimal Penalty)
{
    public const decimal GroupValue = 0.5m;
}

/// <summary>
/// 计分过程中的提示/异常信息(不致命,如未知元素、重复元素、停顿断链)。
/// </summary>
/// <param name="Ordinal">相关元素的顺序号;与具体元素无关时为 null。</param>
/// <param name="Code">相关元素编号;无则为 null。</param>
/// <param name="Message">说明。</param>
public sealed record RoutineIssue(int? Ordinal, string? Code, string Message);

/// <summary>
/// 难度分(D 分)计算结果。
/// </summary>
public sealed record DifficultyScore
{
    public required string Apparatus { get; init; }
    public required string? GymnastId { get; init; }

    /// <summary>录入元素总数(含重复与未知元素的原始条数)。</summary>
    public required int TotalEntries { get; init; }

    /// <summary>难度价值:7 个最高难度不重复元素 + 下法。</summary>
    public required decimal ElementDifficultyValue { get; init; }

    /// <summary>组别要求总分(满分 2.0)。</summary>
    public required decimal GroupRequirementValue { get; init; }

    /// <summary>因组别缺失产生的扣分之和。</summary>
    public required decimal GroupRequirementPenalty { get; init; }

    /// <summary>连接价值总分。</summary>
    public required decimal ConnectionValue { get; init; }

    /// <summary>最终 D 分 = 难度价值 + 组别分 + 连接价值。</summary>
    public required decimal TotalDifficultyScore { get; init; }

    public required IReadOnlyList<CountedElement> CountedElements { get; init; }
    public required IReadOnlyList<GroupRequirement> GroupRequirements { get; init; }
    public required IReadOnlyList<ConnectionAward> ConnectionAwards { get; init; }
    public required IReadOnlyList<RoutineIssue> Issues { get; init; }
}
