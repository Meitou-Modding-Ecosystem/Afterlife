using Meitou.Data.Characters;
using Meitou.Data.Fcs;

namespace Afterlife.Burial;

/// <summary>
/// The kinds of gear with a locker of their own (docs/afterlife.md "Storages"): what the dead wore or carried goes to the locker of its kind
/// first. <see cref="General"/> is everything else.
/// </summary>
public enum GearSlot
{
    /// <summary>
    /// No locker of its own: the grave goods chest or the sarcophagus.
    /// </summary>
    General = 0,

    /// <summary>
    /// Weapons and crossbows.
    /// </summary>
    Weapons = 1,

    /// <summary>
    /// Hats, helmets and masks.
    /// </summary>
    Headgear = 2,

    /// <summary>
    /// Body armour and coats.
    /// </summary>
    BodyArmour = 3,

    /// <summary>
    /// Shirts and vests.
    /// </summary>
    Shirts = 4,

    /// <summary>
    /// Trousers, skirts and leg armour.
    /// </summary>
    LegWear = 5,

    /// <summary>
    /// Boots and shoes.
    /// </summary>
    Footwear = 6,

    /// <summary>
    /// What is worn on the belt.
    /// </summary>
    Belts = 7,

    /// <summary>
    /// Backpacks.
    /// </summary>
    Backpacks = 8,
}

/// <summary>
/// Which locker an item or an item record belongs in.
/// </summary>
public static class GearSlots
{
    /// <summary>
    /// The kinds with a locker, in locker order.
    /// </summary>
    public static readonly IReadOnlyList<GearSlot> Lockers =
        [GearSlot.Weapons, GearSlot.Headgear, GearSlot.BodyArmour, GearSlot.Shirts, GearSlot.LegWear, GearSlot.Footwear, GearSlot.Belts, GearSlot.Backpacks];

    /// <summary>
    /// The locker of an item of record type <paramref name="type"/> and attach slot <paramref name="attach"/> (the record's <c>slot</c>, an
    /// <see cref="AttachSlot"/> value): weapons and crossbows by type, armour by the part of the body it covers, a backpack by being a CONTAINER
    /// worn on the back, anything worn on the belt by its slot; <see cref="GearSlot.General"/> for the rest.
    /// </summary>
    public static GearSlot Of(FcsRecordType type, int attach)
    {
        if (type is FcsRecordType.Weapon or FcsRecordType.Crossbow) return GearSlot.Weapons;
        if (attach == (int)AttachSlot.Belt) return GearSlot.Belts;
        if (type == FcsRecordType.Container) return attach == (int)AttachSlot.Backpack ? GearSlot.Backpacks : GearSlot.General;
        if (type != FcsRecordType.Armour) return GearSlot.General;

        return (AttachSlot)attach switch
        {
            AttachSlot.Hat => GearSlot.Headgear,
            AttachSlot.Body => GearSlot.BodyArmour,
            AttachSlot.Shirt => GearSlot.Shirts,
            AttachSlot.Legs => GearSlot.LegWear,
            AttachSlot.Boots => GearSlot.Footwear,
            _ => GearSlot.General,
        };
    }

    /// <summary>
    /// The string id of the locker for <paramref name="slot"/>; null for <see cref="GearSlot.General"/>.
    /// </summary>
    public static string? LockerId(GearSlot slot) => slot == GearSlot.General ? null : $"{2 + (int)slot}-Afterlife.mod";

    /// <summary>
    /// The kind whose locker has string id <paramref name="record"/>; null for any other record.
    /// </summary>
    public static GearSlot? OfLocker(string record) => Lockers.Cast<GearSlot?>().FirstOrDefault(s => LockerId(s!.Value) == record);
}
