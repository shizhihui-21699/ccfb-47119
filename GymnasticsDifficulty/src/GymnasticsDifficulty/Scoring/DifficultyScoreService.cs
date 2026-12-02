using GymnasticsDifficulty.Data;
using GymnasticsDifficulty.Domain;

namespace GymnasticsDifficulty.Scoring;

/// <summary>
/// 竞技体操难度分(D 分)计算服务。
///
/// 当前实现单杠(MAG HB)规则:
/// <list type="bullet">
/// <item>难度价值 = 7 个最高难度的不重复元素 + 下法(下法强制占一席);</item>
/// <item>同一元素重复出现时只取第一次,重复元素不计难度价值、不参与连接;</item>
/// <item>组别要求:组 I–IV 每组 0.5,缺一组扣 0.5(满分 2.0);</item>
/// <item>连接价值:只认直接连接,元素前标记停顿或中间插入任何元素即断链;</item>
/// <item>下法难度同时计入难度价值,并在明细中单独标记。</item>
/// </list>
/// </summary>
public sealed class DifficultyScoreService
{
    /// <summary>除下法外计入难度价值的最高难度元素个数。</summary>
    public const int CountedNonDismountElements = 7;

    /// <summary>计入难度价值的元素总数(7 + 下法)。</summary>
    public const int TotalCountedElements = 8;

    private readonly IElementCatalogProvider _catalogProvider;
    private readonly IReadOnlyList<IConnectionRule> _connectionRules;

    public DifficultyScoreService(IElementCatalogProvider catalogProvider)
        : this(catalogProvider, CreateDefaultConnectionRules())
    {
    }

    public DifficultyScoreService(
        IElementCatalogProvider catalogProvider,
        IReadOnlyList<IConnectionRule> connectionRules)
    {
        _catalogProvider = catalogProvider ?? throw new ArgumentNullException(nameof(catalogProvider));
        _connectionRules = connectionRules ?? throw new ArgumentNullException(nameof(connectionRules));
    }

    public static IReadOnlyList<IConnectionRule> CreateDefaultConnectionRules() =>
        [new FlightToFlightConnectionRule(), new InbarToFlightConnectionRule()];

    /// <summary>
    /// 计算一套动作的难度分。输入中存在可继续计分的问题(未知编号、重复、停顿、
    /// 下法位置不对)时写入 <see cref="DifficultyScore.Isses"/> 并按规则继续算;
    /// 整套动作没有任何可识别元素时抛 <see cref="RoutineValidationException"/>。
    /// 可继续计分的问题(未知编号、重复、停顿、下法位置不对)写入结果的 Issues。
    /// </summary>
    public DifficultyScore Calculate(Routine routine)
    {
        ArgumentNullException.ThrowIfNull(routine);
        if (string.IsNullOrWhiteSpace(routine.Apparatus))
            throw new RoutineValidationException("器械代码不能为空");
        if (routine.Elements is null || routine.Elements.Count == 0)
            throw new RoutineValidationException("成套动作至少要包含一个元素");

        var catalog = _catalogProvider.GetCatalog(routine.Apparatus);
        var issues = new List<RoutineIssue>();

        // 1. 顺序解析:未知编号记问题并跳过;下法必须在最后一个位置。
        var parsed = new List<ParsedEntry>(routine.Elements.Count);
        ElementDefinition? dismount = null;
        int dismountOrdinal = 0;

        for (int i = 0; i < routine.Elements.Count; i++)
        {
            var entry = routine.Elements[i];
            int ordinal = i + 1;

            if (string.IsNullOrWhiteSpace(entry.Code))
            {
                issues.Add(new RoutineIssue(ordinal, null, "元素编号为空,已忽略"));
                continue;
            }

            if (!catalog.TryGet(entry.Code, out var element))
            {
                issues.Add(new RoutineIssue(ordinal, entry.Code, "难度表中不存在该元素编号,已忽略"));
                continue;
            }

            if (element.IsDismount)
            {
                bool isLastPosition = i == routine.Elements.Count - 1;
                if (dismount is null)
                {
                    dismount = element;
                    dismountOrdinal = ordinal;
                    if (!isLastPosition)
                        issues.Add(new RoutineIssue(ordinal, element.Code,
                            "下法元素不在成套动作的最后位置,仍按下法计分,其后的元素不参与连接"));
                }
                else
                {
                    issues.Add(new RoutineIssue(ordinal, element.Code,
                        $"重复下法已忽略(本套只认第一个下法 {dismount.Code})"));
                    continue;
                }
            }

            parsed.Add(new ParsedEntry(ordinal, element, entry.PauseBefore));
        }

        if (parsed.Count == 0)
            throw new RoutineValidationException("成套动作中没有任何可识别的元素,无法计分");

        if (dismount is null)
            issues.Add(new RoutineIssue(null, null, "成套动作缺少下法(组 IV),组别要求扣除 0.5,且难度价值中无下法一席"));

        // 2. 去重:同一元素只取第一次出现,重复条目标记并排除。
        var seenCodes = new HashSet<string>(StringComparer.Ordinal);
        var unique = new List<ParsedEntry>(parsed.Count);
        foreach (var entry in parsed)
        {
            if (!seenCodes.Add(entry.Element.Code))
            {
                issues.Add(new RoutineIssue(entry.Ordinal, entry.Element.Code,
                    "同一元素重复完成,重复出现不计难度价值且不参与连接"));
                continue;
            }
            unique.Add(entry);
        }

        // 3. 难度价值:非下法元素按难度降序(同分按出场先后)取前 7,加上下法。
        var nonDismount = unique
            .Where(e => !e.Element.IsDismount)
            .OrderByDescending(e => (int)e.Element.Difficulty)
            .ThenBy(e => e.Ordinal)
            .Take(CountedNonDismountElements)
            .ToList();

        var countedEntries = new List<ParsedEntry>(nonDismount);
        if (dismount is not null)
        {
            var dismountEntry = unique.First(e => e.Ordinal == dismountOrdinal);
            countedEntries.Add(dismountEntry);
        }

        var countedSet = countedEntries.Select(e => e.Element.Code).ToHashSet(StringComparer.Ordinal);
        var countedElements = countedEntries
            .OrderBy(e => e.Ordinal)
            .Select(e => new CountedElement(
                e.Ordinal,
                e.Element.Code,
                e.Element.Name,
                e.Element.Group,
                e.Element.Difficulty.Code(),
                e.Element.DifficultyValue,
                e.Element.IsDismount))
            .ToList();

        decimal elementDifficultyValue = countedEntries.Sum(e => e.Element.DifficultyValue);

        // 4. 组别要求:四个组别各 0.5,IV 组需要下法,其余组在去重后的元素中判断。
        var groupRequirements = BuildGroupRequirements(unique, dismount);
        decimal groupRequirementValue = groupRequirements.Sum(g => g.Value);
        decimal groupRequirementPenalty = groupRequirements.Sum(g => g.Penalty);

        // 5. 连接价值:按顺序扫描相邻的唯一元素,停顿/插入即不配对(断链)。
        var connectionAwards = ScanConnections(unique, issues);
        decimal connectionValue = connectionAwards.Sum(c => c.Value);

        decimal total = elementDifficultyValue + groupRequirementValue + connectionValue;

        return new DifficultyScore
        {
            Apparatus = routine.Apparatus,
            GymnastId = routine.GymnastId,
            TotalEntries = routine.Elements.Count,
            ElementDifficultyValue = elementDifficultyValue,
            GroupRequirementValue = groupRequirementValue,
            GroupRequirementPenalty = groupRequirementPenalty,
            ConnectionValue = connectionValue,
            TotalDifficultyScore = total,
            CountedElements = countedElements,
            GroupRequirements = groupRequirements,
            ConnectionAwards = connectionAwards,
            Issues = issues,
        };
    }

    private static List<GroupRequirement> BuildGroupRequirements(List<ParsedEntry> unique, ElementDefinition? dismount)
    {
        var presentGroups = unique
            .Where(e => !e.Element.IsDismount)
            .Select(e => e.Element.Group)
            .ToHashSet();

        var result = new List<GroupRequirement>(4);
        foreach (ElementGroup group in Enum.GetValues<ElementGroup>())
        {
            bool satisfied = group == ElementGroup.Dismount
                ? dismount is not null
                : presentGroups.Contains(group);

            result.Add(new GroupRequirement(
                group,
                satisfied,
                satisfied ? GroupRequirement.GroupValue : 0m,
                satisfied ? 0m : GroupRequirement.GroupValue));
        }
        return result;
    }

    private List<ConnectionAward> ScanConnections(List<ParsedEntry> unique, List<RoutineIssue> issues)
    {
        var awards = new List<ConnectionAward>();

        // 相邻配对:unique 本身就是去掉未知/重复元素后的实际完成序列。
        // 后一元素标记了 PauseBefore,或二者在原始录入中并不相邻(中间插过元素),
        // 都视为连接中断,不产生连接价值。
        for (int i = 0; i < unique.Count - 1; i++)
        {
            var first = unique[i];
            var second = unique[i + 1];

            if (second.PauseBefore)
            {
                issues.Add(new RoutineIssue(second.Ordinal, second.Element.Code,
                    $"元素前存在停顿,与前一元素 {first.Element.Code} 的直接连接中断,无连接价值"));
                continue;
            }

            if (second.Ordinal != first.Ordinal + 1)
            {
                issues.Add(new RoutineIssue(second.Ordinal, second.Element.Code,
                    $"与前一有效元素 {first.Element.Code} 之间存在被忽略的插入元素,连接中断,无连接价值"));
                continue;
            }

            foreach (var rule in _connectionRules)
            {
                if (rule.TryEvaluate(first.Element, second.Element, out decimal value))
                {
                    awards.Add(new ConnectionAward(
                        first.Ordinal, first.Element.Code,
                        second.Ordinal, second.Element.Code,
                        value, rule.Description));
                    break; // 一对元素最多命中一条规则
                }
            }
        }

        return awards;
    }

    private sealed record ParsedEntry(int Ordinal, ElementDefinition Element, bool PauseBefore);
}

/// <summary>输入成套动作无法计分时抛出(空成套、无任何可识别元素等)。</summary>
public sealed class RoutineValidationException : Exception
{
    public RoutineValidationException(string message) : base(message)
    {
    }
}
