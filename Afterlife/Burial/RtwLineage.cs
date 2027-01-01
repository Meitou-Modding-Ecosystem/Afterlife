using System.Reflection;
using System.Text.Json;
using Meitou.Simulation;

namespace Afterlife.Burial;

/// <summary>
/// Keeps the buried in Repopulate The Wasteland's family tree (docs/afterlife.md "Repopulate The Wasteland"): a body the undertaker removes leaves
/// the world, and RTW's lineage names someone no longer in the world only from what was registered for it, so each buried character with a
/// lasting id has its name registered through RTW's public API (<c>RepopulateApi.RegisterFamily</c>) first. Found by reflection: without RTW this
/// does nothing.
/// </summary>
public static class RtwLineage
{
    /// <summary>
    /// RTW's API type.
    /// </summary>
    const string ApiType = "RepopulateTheWasteland.RepopulateApi";

    /// <summary>
    /// The name this mod registers under.
    /// </summary>
    const string Source = "afterlife";

    /// <summary>
    /// RTW's <c>RegisterFamily(World, string, string)</c>, looked up once; null without RTW.
    /// </summary>
    static readonly Lazy<MethodInfo?> Register = new(Find);

    /// <summary>
    /// The JSON RTW's API takes for one person with a name and no parents given (they keep what RTW has).
    /// </summary>
    public static string Json(ulong lasting, string name) =>
        JsonSerializer.Serialize(new { people = new[] { new { id = $"L:{lasting}", name } } });

    /// <summary>
    /// Registers the name of the character with lasting id <paramref name="lasting"/>; null when registered or RTW is not running, else RTW's
    /// reason. On the thread that ticks the world.
    /// </summary>
    public static string? Keep(World world, ulong lasting, string name)
    {
        if (lasting == 0 || Register.Value is not { } register) return null;

        try
        {
            return register.Invoke(null, [world, Source, Json(lasting, name)]) as string;
        }
        catch (TargetInvocationException e)
        {
            return e.InnerException?.Message ?? e.Message;
        }
    }

    /// <summary>
    /// RTW's method in the loaded assemblies.
    /// </summary>
    static MethodInfo? Find() =>
        AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType(ApiType, throwOnError: false))
            .OfType<Type>()
            .Select(t => t.GetMethod("RegisterFamily", BindingFlags.Public | BindingFlags.Static, [typeof(World), typeof(string), typeof(string)]))
            .FirstOrDefault(m => m is not null);
}
