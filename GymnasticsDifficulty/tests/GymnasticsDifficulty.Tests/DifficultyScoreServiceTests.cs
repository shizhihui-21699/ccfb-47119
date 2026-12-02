using GymnasticsDifficulty.Data;
using GymnasticsDifficulty.Domain;
using GymnasticsDifficulty.Scoring;
using Xunit;

namespace GymnasticsDifficulty.Tests;

public class DifficultyScoreServiceTests
{
    private static DifficultyScoreService CreateService() =>
        new(new EmbeddedElementCatalogProvider());

    private static Routine Routine(params RoutineElement[] elements) =>
        new(EmbeddedElementCatalogProvider.HorizontalBar, null, elements);

    private static RoutineElement E(string code, bool pauseBefore = false) => new(code, pauseBefore);

    [Fact]
    public void FullRoutine_difficulty_groups_connections_and_dismount_all_score()
    {
        // 顺序: 组I / 组III+飞行 / 飞行+飞行 / 下法
        var service = CreateService();
        var routine = Routine(
            E("HB-I-03"),   // 1 C  组I
            E("HB-III-07"), // 2 D  组III
            E("HB-II-01"),  // 3 D  飞行 -> 2+3: III+飞行 D+D = 0.1
            E("HB-II-02"),  // 4 E  飞行 -> 3+4: 飞行+飞行 D+E = 0.2
            E("HB-I-01"),   // 5 B  组I
            E("HB-III-01"),// 6 B  组III
            E("HB-II-05"),  // 7 D  飞行
            E("HB-II-08"),  // 8 D  飞行 -> 7+8: D+D = 0.1
            E("HB-I-02"),   // 9 B  组I
            E("HB-II-13"),  // 10 D 飞行
            E("HB-IV-10")); // 11 H 下法

        var score = service.Calculate(routine);

        // 前7(不含下法): E + 5个D + C = 0.5 + 0.4*5 + 0.3 = 2.8;下法 H = 0.8
        Assert.Equal(2.8m, score.CountedElements.Where(e => !e.IsDismount).Sum(e => e.DifficultyValue));
        Assert.Equal(3.6m, score.ElementDifficultyValue);
        Assert.Equal(2.0m, score.GroupRequirementValue);       // 四组齐全
        Assert.Equal(0m, score.GroupRequirementPenalty);
        Assert.Equal(0.4m, score.ConnectionValue);             // 0.1 + 0.2 + 0.1
        Assert.Equal(6.0m, score.TotalDifficultyScore);        // 3.6 + 2.0 + 0.4
        Assert.Equal(8, score.CountedElements.Count);          // 7 + 下法
        Assert.Single(score.CountedElements, e => e.IsDismount);
        Assert.Equal("HB-IV-10", score.CountedElements[^1].Code);
        Assert.Empty(score.Issues);
    }

    [Fact]
    public void Repeated_element_counts_once_and_never_forms_connections()
    {
        var service = CreateService();
        var routine = Routine(
            E("HB-II-01"),  // 1 D 飞行(首次,计分)
            E("HB-II-01"),  // 2 重复:不计分、不连接
            E("HB-II-02"),  // 3 E 飞行:与1之间隔着重复元素,断链
            E("HB-IV-03")); // 4 C 下法

        var score = service.Calculate(routine);

        Assert.Empty(score.ConnectionAwards);
        Assert.Equal(0m, score.ConnectionValue);
        // 非下法唯一: D、E;下法 C
        Assert.Equal(0.4m + 0.5m + 0.3m, score.ElementDifficultyValue);
        Assert.Contains(score.Issues, i => i.Ordinal == 2 && i.Code == "HB-II-01");
    }

    [Fact]
    public void Only_top_seven_unique_elements_plus_dismount_are_counted()
    {
        var service = CreateService();
        // 7 个飞行元素(5D+2E)加 1 个 C 组元素共 8 个非下法;C 难度最低,被挤出前 7
        var routine = Routine(
            E("HB-II-01"), // D
            E("HB-II-04"), // D
            E("HB-II-05"), // D
            E("HB-II-08"), // D
            E("HB-II-13"), // D
            E("HB-II-02"), // E
            E("HB-II-06"), // E
            E("HB-I-03"),  // C  <- 第 8 个非下法,难度最低,被挤出
            E("HB-IV-04")); // D 下法

        var score = service.Calculate(routine);

        Assert.Equal(8, score.CountedElements.Count);
        Assert.DoesNotContain(score.CountedElements, e => e.Code == "HB-I-03");
        Assert.Contains(score.CountedElements, e => e.Code == "HB-IV-04" && e.IsDismount);
        // 5*D + 2*E + 下法 D = 2.0 + 1.0 + 0.4
        Assert.Equal(3.4m, score.ElementDifficultyValue);
    }

    [Fact]
    public void Pause_breaks_direct_connection_between_two_flights()
    {
        var service = CreateService();
        var routine = Routine(
            E("HB-II-01"),            // D 飞行
            E("HB-II-02", pauseBefore: true), // E 飞行,但前面停顿
            E("HB-IV-03"));

        var score = service.Calculate(routine);

        Assert.Empty(score.ConnectionAwards);
        Assert.Equal(0m, score.ConnectionValue);
        Assert.Contains(score.Issues, i => i.Ordinal == 2 && i.Message.Contains("停顿"));
    }

    [Fact]
    public void Missing_groups_each_cost_half_point_and_missing_dismount_is_reported()
    {
        var service = CreateService();
        // 只有组 I、组 II 元素,没有组 III,也没有下法
        var routine = Routine(
            E("HB-I-01"),
            E("HB-I-03"),
            E("HB-II-01"));

        var score = service.Calculate(routine);

        Assert.Equal(1.0m, score.GroupRequirementValue);   // I、II 满足
        Assert.Equal(1.0m, score.GroupRequirementPenalty); // III、IV 缺失
        Assert.False(score.GroupRequirements.Single(g => g.Group == ElementGroup.Inbar).Satisfied);
        Assert.False(score.GroupRequirements.Single(g => g.Group == ElementGroup.Dismount).Satisfied);
        Assert.DoesNotContain(score.CountedElements, e => e.IsDismount);
        Assert.Equal(3, score.CountedElements.Count);      // 7 是上限,实际只有 3 个可计元素
        Assert.Contains(score.Issues, i => i.Message.Contains("缺少下法"));
    }

    [Fact]
    public void Unknown_and_blank_codes_are_ignored_but_break_adjacency()
    {
        var service = CreateService();
        var routine = Routine(
            E("HB-II-01"),     // 1 D 飞行
            E("HB-UNKNOWN"),   // 2 未知,被忽略 -> 断链
            E("HB-II-02"),     // 3 E 飞行,与1不再相邻
            E(""),             // 4 空编号
            E("HB-IV-03"));    // 5 下法

        var score = service.Calculate(routine);

        Assert.Empty(score.ConnectionAwards);
        Assert.Equal(2, score.Issues.Count(i => i.Message.Contains("已忽略")));
        Assert.Contains(score.Issues, i => i.Ordinal == 2);
        Assert.Equal(0.4m + 0.5m + 0.3m, score.ElementDifficultyValue);
    }

    [Fact]
    public void Inbar_to_flight_connection_uses_dedicated_rule()
    {
        var service = CreateService();
        var routine = Routine(
            E("HB-III-07"), // 1 D 组III
            E("HB-II-02"),  // 2 E 飞行 -> D + E = 0.2
            E("HB-IV-04"));

        var score = service.Calculate(routine);

        var award = Assert.Single(score.ConnectionAwards);
        Assert.Equal(0.2m, award.Value);
        Assert.Contains("组III", award.Rule);
    }

    [Fact]
    public void Dismount_never_earns_connection_value()
    {
        var service = CreateService();
        var routine = Routine(
            E("HB-II-01"), // D 飞行
            E("HB-IV-05")); // E 下法(不是飞行),且下法不参与连接

        var score = service.Calculate(routine);

        Assert.Empty(score.ConnectionAwards);
    }

    [Fact]
    public void Empty_routine_and_unrecognized_only_routine_throw()
    {
        var service = CreateService();

        Assert.Throws<RoutineValidationException>(
            () => service.Calculate(new Routine("HB", null, Array.Empty<RoutineElement>())));

        Assert.Throws<RoutineValidationException>(
            () => service.Calculate(Routine(E("HB-NOPE"), E("HB-NOPE2"))));
    }

    [Fact]
    public void Unsupported_apparatus_throws_not_supported()
    {
        var service = CreateService();
        Assert.Throws<NotSupportedException>(
            () => service.Calculate(new Routine("FX", null, new[] { E("HB-I-01") })));
    }

    [Fact]
    public void Dismount_not_in_last_position_is_flagged_but_still_counts()
    {
        var service = CreateService();
        var routine = Routine(
            E("HB-IV-03"), // 下法出现在中间
            E("HB-I-01"));

        var score = service.Calculate(routine);

        Assert.Contains(score.Issues, i => i.Message.Contains("最后位置"));
        Assert.Contains(score.CountedElements, e => e.IsDismount);
    }

    [Fact]
    public void Catalog_loads_all_demo_elements_and_covers_four_groups()
    {
        var provider = new EmbeddedElementCatalogProvider();
        var catalog = provider.GetCatalog("HB");

        Assert.Equal(42, catalog.Elements.Count);
        foreach (ElementGroup group in Enum.GetValues<ElementGroup>())
            Assert.Contains(catalog.Elements, e => e.Group == group);
        Assert.All(catalog.Elements, e => Assert.Equal(e.IsDismount, e.Group == ElementGroup.Dismount));
    }
}
