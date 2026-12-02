namespace GymnasticsDifficulty.Domain;

/// <summary>
/// 裁判按顺序录入的一个成套元素。
/// </summary>
/// <param name="Code">难度表中的元素编号。</param>
/// <param name="PauseBefore">
/// 本元素之前是否出现停顿/中断。为 true 时它与前一元素的直接连接断开,
/// 二者之间不产生连接价值。
/// </param>
public sealed record RoutineElement(string Code, bool PauseBefore = false);

/// <summary>
/// 一套完整动作。
/// </summary>
/// <param name="Apparatus">器械代码(当前支持 "HB" 单杠)。</param>
/// <param name="GymnastId">运动员标识,可选。</param>
/// <param name="Elements">按完成顺序录入的元素。</param>
public sealed record Routine(string Apparatus, string? GymnastId, IReadOnlyList<RoutineElement> Elements);
