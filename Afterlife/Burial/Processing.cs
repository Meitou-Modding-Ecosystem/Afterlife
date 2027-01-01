using Meitou.Simulation;

namespace Afterlife.Burial;

/// <summary>
/// How long an undertaker prepares a body (docs/afterlife.md "Preparing the dead"): from <see cref="LongestMinutes"/> at Labouring 0 down to
/// <see cref="ShortestMinutes"/> at 100, in a straight line, as minutes of play at normal speed.
/// </summary>
public static class Processing
{
    /// <summary>
    /// Minutes at normal speed an undertaker with no Labouring takes.
    /// </summary>
    public const double LongestMinutes = 20;

    /// <summary>
    /// Minutes at normal speed an undertaker with Labouring 100 takes.
    /// </summary>
    public const double ShortestMinutes = 1;

    /// <summary>
    /// The highest Labouring counted.
    /// </summary>
    public const float TopSkill = 100;

    /// <summary>
    /// Minutes at normal speed for an undertaker of Labouring <paramref name="labouring"/> (clamped to 0 to <see cref="TopSkill"/>).
    /// </summary>
    public static double Minutes(float labouring)
    {
        double share = Math.Clamp(float.IsFinite(labouring) ? labouring : 0, 0, TopSkill) / TopSkill;
        return LongestMinutes - (LongestMinutes - ShortestMinutes) * share;
    }

    /// <summary>
    /// <see cref="Minutes"/> in game hours (one game hour is <see cref="World.SecondsPerGameHour"/> seconds at normal speed).
    /// </summary>
    public static double GameHours(float labouring) => Minutes(labouring) * 60 / World.SecondsPerGameHour;
}
