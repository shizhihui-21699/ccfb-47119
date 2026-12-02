using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using GymnasticsDifficulty.Domain;

namespace GymnasticsDifficulty.Data;

/// <summary>
/// 器械难度表提供者,按器械代码返回元素目录。
/// </summary>
public interface IElementCatalogProvider
{
    /// <summary>支持的器械代码。</summary>
    IReadOnlyCollection<string> SupportedApparatus { get; }

    /// <summary>取指定器械的元素目录;不支持的器械抛 <see cref="NotSupportedException"/>。</summary>
    ElementCatalog GetCatalog(string apparatus);
}

/// <summary>
/// 一个器械的元素难度表,按编号检索。
/// </summary>
public sealed class ElementCatalog
{
    private readonly Dictionary<string, ElementDefinition> _byCode;

    public string Apparatus { get; }
    public IReadOnlyCollection<ElementDefinition> Elements { get; }

    public ElementCatalog(string apparatus, IReadOnlyCollection<ElementDefinition> elements)
    {
        Apparatus = apparatus;
        Elements = elements;
        _byCode = elements.ToDictionary(e => e.Code, StringComparer.Ordinal);
    }

    public bool TryGet(string code, out ElementDefinition element) => _byCode.TryGetValue(code, out element!);

    public ElementDefinition Get(string code) =>
        _byCode.TryGetValue(code, out var element)
            ? element
            : throw new KeyNotFoundException($"器械 {Apparatus} 的难度表中不存在元素 {code}");
}

/// <summary>
/// 默认实现:从嵌入资源 horizontal-bar-elements.json 加载单杠难度表。
/// 接入官方难度表时替换该 JSON 或提供新的 <see cref="IElementCatalogProvider"/> 实现即可。
/// </summary>
public sealed class EmbeddedElementCatalogProvider : IElementCatalogProvider
{
    public const string HorizontalBar = "HB";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly Lazy<IReadOnlyDictionary<string, ElementCatalog>> _catalogs;

    public EmbeddedElementCatalogProvider()
    {
        _catalogs = new Lazy<IReadOnlyDictionary<string, ElementCatalog>>(Load);
    }

    public IReadOnlyCollection<string> SupportedApparatus => _catalogs.Value.Keys.ToArray();

    public ElementCatalog GetCatalog(string apparatus)
    {
        if (string.IsNullOrWhiteSpace(apparatus))
            throw new ArgumentException("器械代码不能为空", nameof(apparatus));

        if (_catalogs.Value.TryGetValue(apparatus, out var catalog))
            return catalog;

        throw new NotSupportedException($"暂不支持的器械: {apparatus},当前支持: {string.Join(", ", SupportedApparatus)}");
    }

    private static IReadOnlyDictionary<string, ElementCatalog> Load()
    {
        var assembly = Assembly.GetExecutingAssembly();
        const string resourceName = "GymnasticsDifficulty.Data.horizontal-bar-elements.json";

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"嵌入资源缺失: {resourceName}");
        using var reader = new StreamReader(stream);

        var elements = JsonSerializer.Deserialize<List<ElementDefinition>>(reader.ReadToEnd(), JsonOptions)
            ?? throw new InvalidOperationException("单杠难度表 JSON 反序列化结果为空");

        if (elements.Count == 0)
            throw new InvalidOperationException("单杠难度表为空");

        var duplicate = elements.GroupBy(e => e.Code).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new InvalidOperationException($"单杠难度表存在重复元素编号: {duplicate.Key}");

        return new Dictionary<string, ElementCatalog>(StringComparer.Ordinal)
        {
            [HorizontalBar] = new ElementCatalog(HorizontalBar, elements),
        };
    }
}
