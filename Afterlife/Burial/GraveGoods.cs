namespace Afterlife.Burial;

/// <summary>
/// What kind of storage near a sarcophagus a spot is.
/// </summary>
public enum StorageKind
{
    /// <summary>
    /// A locker for one <see cref="GearSlot"/>.
    /// </summary>
    Locker,

    /// <summary>
    /// A grave goods chest: any item.
    /// </summary>
    Chest,

    /// <summary>
    /// The sarcophagus the body was prepared at: any item, the last choice.
    /// </summary>
    Sarcophagus,
}

/// <summary>
/// A storage that may take the dead's things: the building's id, its kind, the gear its locker takes (<see cref="GearSlot.General"/> for a chest
/// or the sarcophagus) and its distance from the sarcophagus in world units.
/// </summary>
public sealed record StorageSpot(string Site, StorageKind Kind, GearSlot Slot, float Distance);

/// <summary>
/// Where the dead's things go (docs/afterlife.md "Grave goods"): each item to the nearest locker of its kind within <see cref="Reach"/> of the
/// sarcophagus, then the nearest grave goods chest, then the sarcophagus itself; what none has room for is laid on the ground by the sarcophagus.
/// </summary>
public static class GraveGoods
{
    /// <summary>
    /// How far from the sarcophagus a storage may stand, in world units (10 to a metre): 20 m.
    /// </summary>
    public const float Reach = 200;

    /// <summary>
    /// The storages to try for an item of <paramref name="slot"/>, in order: its lockers nearest first, the chests nearest first, then the
    /// sarcophagus. Spots past <see cref="Reach"/> and lockers of another kind are left out; ties keep the order given.
    /// </summary>
    public static List<StorageSpot> Order(GearSlot slot, IEnumerable<StorageSpot> spots)
    {
        var near = spots.Where(s => s.Distance <= Reach).ToList();
        return
        [
            .. near.Where(s => s.Kind == StorageKind.Locker && s.Slot == slot && slot != GearSlot.General).OrderBy(s => s.Distance),
            .. near.Where(s => s.Kind == StorageKind.Chest).OrderBy(s => s.Distance),
            .. near.Where(s => s.Kind == StorageKind.Sarcophagus),
        ];
    }
}
