using GymnasticsDifficulty.Data;
using GymnasticsDifficulty.Domain;
using GymnasticsDifficulty.Scoring;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IElementCatalogProvider, EmbeddedElementCatalogProvider>();
builder.Services.AddSingleton(sp =>
    new DifficultyScoreService(sp.GetRequiredService<IElementCatalogProvider>()));

var app = builder.Build();

// 健康检查/服务信息
app.MapGet("/", (IElementCatalogProvider provider) => Results.Ok(new
{
    service = "gymnastics-difficulty",
    supportedApparatus = provider.SupportedApparatus,
    scoring = new
    {
        countedElements = DifficultyScoreService.TotalCountedElements,
        nonDismountSlots = DifficultyScoreService.CountedNonDismountElements,
        groupRequirementMax = 2.0m,
    },
}));

// 难度分计算
app.MapPost("/score", (ScoreRequest request, DifficultyScoreService service) =>
{
    if (string.IsNullOrWhiteSpace(request.Apparatus))
        return Results.BadRequest(new { error = "apparatus 不能为空" });
    if (request.Elements is null || request.Elements.Count == 0)
        return Results.BadRequest(new { error = "elements 至少包含一个元素" });

    var routine = new Routine(
        request.Apparatus.Trim(),
        request.GymnastId,
        request.Elements
            .Where(e => e is not null)
            .Select(e => new RoutineElement(e.Code, e.PauseBefore))
            .ToList());

    try
    {
        var score = service.Calculate(routine);
        return Results.Ok(score);
    }
    catch (NotSupportedException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (RoutineValidationException ex)
    {
        return Results.UnprocessableEntity(new { error = ex.Message });
    }
});

app.Run();

/// <summary>计分请求。</summary>
/// <param name="Apparatus">器械代码,当前支持 "HB"(单杠)。</param>
/// <param name="GymnastId">运动员标识,可选。</param>
/// <param name="Elements">按完成顺序录入的元素。</param>
public sealed record ScoreRequest(string Apparatus, string? GymnastId, List<ElementEntry> Elements);

/// <summary>请求中的单个元素。</summary>
/// <param name="Code">难度表元素编号。</param>
/// <param name="PauseBefore">本元素前是否有停顿/中断(断开与前一元素的直接连接)。</param>
public sealed record ElementEntry(string Code, bool PauseBefore = false);
