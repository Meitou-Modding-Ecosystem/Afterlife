using System.Numerics;
using Afterlife.Records;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Items;

namespace Afterlife.Burial;

/// <summary>
/// The end of a preparation (docs/afterlife.md "Preparing the dead"): the body's things go to the storages near the sarcophagus, the person goes
/// into the book of the dead (and RTW's family tree keeps its name), the body is disposed of, and a grave marker for it is put in the sarcophagus.
/// Serial phases only.
/// </summary>
public static class Burying
{
    /// <summary>
    /// Buries the body in <paramref name="body"/> at the sarcophagus <paramref name="site"/>; returns the book's entry, or null when the body or the
    /// sarcophagus is gone (nothing is done then).
    /// </summary>
    public static BuriedPerson? Bury(World world, ItemFactory items, BookOfTheDead book, int body, BuildSite site)
    {
        var table = world.Characters;
        if (table.Cold(body) is not { } dead || dead.Inventory is null) return null;

        var id = table.IdOf(body);
        ulong had = dead.LastingId.Value;
        ulong lasting = had != 0 ? had : world.LastingIds.GetOrGive(id).Value;
        var person = book.Add(lasting, dead.Name, dead.Race?.StringId ?? "", dead.IsPlayer, world.GameHours, Skills(dead));

        var spots = Spots(world, site);
        Empty(world, dead.Inventory, spots, site.Position);
        if (had != 0) RtwLineage.Keep(world, had, dead.Name);

        world.Uniques.Left(id);
        table.Remove(id);
        LeaveMarker(world, items, person, spots, site.Position);
        world.Machines.Touch();
        return person;
    }

    /// <summary>
    /// Every skill of <paramref name="dead"/> by stat number.
    /// </summary>
    static Dictionary<int, float> Skills(Meitou.Simulation.CharacterCold dead)
    {
        var skills = new Dictionary<int, float>();
        if (dead.Stats is not { } stats) return skills;

        for (var s = StatsEnumerated.Strength; s < StatsEnumerated.End; s++) skills[(int)s] = stats[s];
        return skills;
    }

    /// <summary>
    /// The storages of the sarcophagus's owner within <see cref="GraveGoods.Reach"/> of it that may take the dead's things, and the sarcophagus.
    /// </summary>
    public static List<StorageSpot> Spots(World world, BuildSite site)
    {
        var spots = new List<StorageSpot> { new(site.Id, StorageKind.Sarcophagus, GearSlot.General, 0) };
        foreach (var other in world.Buildings.All)
        {
            if (other == site || !other.Complete || other.Destroyed || other.Owner != site.Owner) continue;

            float distance = Vector3.Distance(other.Position, site.Position);
            if (distance > GraveGoods.Reach) continue;

            if (other.Record == Ids.GraveGoodsChest) spots.Add(new(other.Id, StorageKind.Chest, GearSlot.General, distance));
            else if (GearSlots.OfLocker(other.Record) is { } slot) spots.Add(new(other.Id, StorageKind.Locker, slot, distance));
        }

        return spots;
    }

    /// <summary>
    /// Moves everything in <paramref name="inventory"/> to the storages: the contents of bags first, then the bags, worn backpacks last.
    /// </summary>
    static void Empty(World world, Inventory inventory, List<StorageSpot> spots, Vector3 at)
    {
        var things = inventory.Items.OrderBy(i => i.Section == "backpack_attach" ? 1 : 0).ToList();
        foreach (var item in things)
        {
            if (item.Contents is { } bag)
                foreach (var inner in bag.Items.ToList()) Put(world, bag, inner, spots, at);

            Put(world, inventory, item, spots, at);
        }
    }

    /// <summary>
    /// Puts <paramref name="item"/> from <paramref name="owner"/> into the first storage with room (<see cref="GraveGoods.Order"/>), as much of a
    /// stack as fits in each; what is left lies on the ground at <paramref name="at"/>.
    /// </summary>
    static void Put(World world, Inventory owner, ItemInstance item, List<StorageSpot> spots, Vector3 at)
    {
        foreach (var spot in GraveGoods.Order(GearSlots.Of(item.Type, item.AttachSlot), spots))
        {
            if (!owner.Items.Contains(item)) return;
            if (world.Machines.Find(spot.Site)?.Storage is not { } storage) continue;

            InventoryCommands.MoveUnits(owner, item, 0, storage);
        }

        if (!owner.Items.Remove(item)) return;

        item.Death = false;
        world.GroundItems.Drop(item, at, 0);
    }

    /// <summary>
    /// A grave marker for <paramref name="person"/> in the sarcophagus (or the first storage with room), else on the ground.
    /// </summary>
    static void LeaveMarker(World world, ItemFactory items, BuriedPerson person, List<StorageSpot> spots, Vector3 at)
    {
        if (items.Create(Ids.GraveMarker) is not { } marker) return;

        marker.SetTag(AfterlifeMod.Id, MarkerTag.Make(person.Number, person.Name));
        var order = spots.Where(s => s.Kind == StorageKind.Sarcophagus).Concat(GraveGoods.Order(GearSlot.General, spots));
        foreach (var spot in order)
            if (world.Machines.Find(spot.Site)?.Storage is { } storage && storage.Add(marker)) return;

        world.GroundItems.Drop(marker, at, 0);
    }
}
