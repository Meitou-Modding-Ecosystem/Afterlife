namespace Afterlife.Records;

/// <summary>
/// The string ids of the records the mod makes in its data phase, and its numbers (README "Numbers", block 5900-5999).
/// </summary>
public static class Ids
{
    /// <summary>
    /// The sarcophagus: where undertakers bring and prepare the dead, with general storage inside.
    /// </summary>
    public const string Sarcophagus = "1-Afterlife.mod";

    /// <summary>
    /// The lockers' storage FUNCTIONALITY (a resource storage, so their item lists count).
    /// </summary>
    public const string LockerFunction = "2-Afterlife.mod";

    /// <summary>
    /// The grave goods chest: general storage for what the dead leave behind.
    /// </summary>
    public const string GraveGoodsChest = "11-Afterlife.mod";

    /// <summary>
    /// The grave marker item each burial leaves.
    /// </summary>
    public const string GraveMarker = "12-Afterlife.mod";

    /// <summary>
    /// The tombstones built from a grave marker, one per look.
    /// </summary>
    public static readonly IReadOnlyList<string> Tombstones = ["13-Afterlife.mod", "14-Afterlife.mod", "15-Afterlife.mod"];

    /// <summary>
    /// The Undertaker job's task type.
    /// </summary>
    public const int UndertakerJob = 5900;
}
