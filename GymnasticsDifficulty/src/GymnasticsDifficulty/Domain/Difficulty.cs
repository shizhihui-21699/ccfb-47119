namespace GymnasticsDifficulty.Domain;

/// <summary>
/// FIG 元素难度等级(A–I),每高一级难度价值加 0.1。
/// </summary>
public enum Difficulty
{
    A = 1,
    B = 2,
    C = 3,
    D = 4,
    E = 5,
    F = 6,
    G = 7,
    H = 8,
    I = 9,
}

public static class DifficultyExtensions
{
    /// <summary>难度价值分值,如 D 级 = 0.4。</summary>
    public static decimal Value(this Difficulty difficulty) => (decimal)(int)difficulty / 10m;

    public static string Code(this Difficulty difficulty) => ((int)difficulty) switch
    {
        1 => "A",
        2 => "B",
        3 => "C",
        4 => "D",
        5 => "E",
        6 => "F",
        7 => "G",
        8 => "H",
        9 => "I",
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty)),
    };
}
