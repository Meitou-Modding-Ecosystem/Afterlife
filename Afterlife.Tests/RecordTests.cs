using Afterlife.Burial;
using Afterlife.Records;
using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Construction;

namespace Afterlife.Tests;

/// <summary>
/// The records the data phase makes (docs/afterlife.md "Buildings"), on a small synthetic game: the storages, the lockers' item lists and what
/// the game then lets into them, the tombstones' cost, the marker and the build menu unlock.
/// </summary>
public sealed class RecordTests
{
    /// <summary>
    /// The synthetic items: a katana, a helmet, a shirt, a backpack, a belt lantern and steel bars.
    /// </summary>
    const string Katana = "katana", Helmet = "helmet", Shirt = "shirt", Backpack = "backpack", Lantern = "lantern", Bars = "bars";

    /// <summary>
    /// A record as a mod file has it.
    /// </summary>
    static FcsRecord Record(string id, FcsRecordType type, string name) => new() { StringId = id, Flags = 0x10, Name = name, RecordType = type };

    /// <summary>
    /// An item record of <paramref name="type"/> with <paramref name="slot"/> (none: no slot field).
    /// </summary>
    static FcsRecord Item(string id, FcsRecordType type, AttachSlot? slot)
    {
        var item = Record(id, type, id);
        if (slot is { } s) item.Ints["slot"] = (int)s;
        return item;
    }

    /// <summary>
    /// A game with General storage, the Storage Chest, the stone pile, raw stone, the items, the start research and one start listing another.
    /// </summary>
    static GameDatabase Game()
    {
        var general = Record(AfterlifeRecords.GeneralStorage, FcsRecordType.BuildingFunctionality, "General storage");
        general.Ints["function"] = 13;
        var chest = Record(AfterlifeRecords.ChestLook, FcsRecordType.Building, "Storage Chest");
        chest.References["functionality"] = [new FcsReference(AfterlifeRecords.GeneralStorage, 0, 0, 0)];
        chest.Ints["build materials"] = 2;
        chest.Ints["storage size width"] = 18;
        chest.Ints["storage size height"] = 18;
        var stones = Record(AfterlifeRecords.StoneLook, FcsRecordType.Building, "Storage: Stones");
        stones.References["limit inventory"] = [new FcsReference("stone", 0, 0, 0)];
        stones.Bools["has inventory"] = true;
        stones.Ints["build materials"] = 2;
        var stone = Record(AfterlifeRecords.MarkerLook, FcsRecordType.Item, "Raw Stone");
        stone.Ints["item function"] = 7;
        var start = Record(AfterlifeRecords.DefaultStart, FcsRecordType.Research, "_Default Start");
        var other = Record("other-research", FcsRecordType.Research, "Freedom");
        var startoff = Record("startoff", FcsRecordType.NewGameStartoff, "Freedom Seekers");
        startoff.References["research"] = [new FcsReference(other.StringId, 0, 0, 0)];

        var file = new FcsFile();
        file.Records.AddRange([general, chest, stones, stone, start, other, startoff,
            Item(Katana, FcsRecordType.Weapon, AttachSlot.Weapon), Item(Helmet, FcsRecordType.Armour, AttachSlot.Hat),
            Item(Shirt, FcsRecordType.Armour, AttachSlot.Shirt), Item(Backpack, FcsRecordType.Container, AttachSlot.Backpack),
            Item(Lantern, FcsRecordType.Item, AttachSlot.Belt), Item(Bars, FcsRecordType.Item, null)]);
        var db = new GameDatabase();
        db.Apply(file, "test.mod");
        return db;
    }

    /// <summary>
    /// <see cref="Game"/> with the mod's records and the lockers' item lists applied, as after both data passes.
    /// </summary>
    static GameDatabase Played()
    {
        var db = Game();
        var file = new FcsFile();
        file.Records.AddRange(AfterlifeRecords.Build(db));
        db.Apply(file, "Afterlife.mod");

        var late = new FcsFile();
        foreach (var (slot, items) in AfterlifeRecords.LockerItems(db))
        {
            var edit = new FcsRecord { StringId = GearSlots.LockerId(slot)!, RecordType = FcsRecordType.Building, Name = "", Flags = 1 };
            edit.References["limit inventory"] = [.. AfterlifeRecords.LimitList(edit.StringId, items).Select(i => new FcsReference(i, 0, 0, 0))];
            late.Records.Add(edit);
        }

        db.Apply(late, "Afterlife.mod");
        return db;
    }

    [Fact]
    public void Every_building_and_the_marker_are_made()
    {
        var ids = AfterlifeRecords.Build(Game()).Select(r => r.StringId).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
        foreach (string building in AfterlifeRecords.Buildings) Assert.Contains(building, ids);
        Assert.Contains(Ids.GraveMarker, ids);
    }

    [Fact]
    public void Nothing_is_made_without_a_storage_to_copy() => Assert.Empty(AfterlifeRecords.Build(new GameDatabase()));

    [Fact]
    public void The_sarcophagus_and_the_chest_are_general_storages_of_any_item()
    {
        var db = Played();
        foreach (string id in new[] { Ids.Sarcophagus, Ids.GraveGoodsChest })
        {
            var machine = MachineData.From(db, db.Find(id)!)!;

            Assert.True(machine.IsStorage);
            Assert.Empty(machine.StorageLimit);
            Assert.True(machine.TakesByHand(Katana, FcsRecordType.Weapon));
            Assert.True(machine.TakesByHand(Bars, FcsRecordType.Item));
            Assert.True(machine.Accepts(Bars, FcsRecordType.Item));
        }
    }

    [Fact]
    public void Each_locker_takes_its_own_gear_from_haulers_and_hands_and_nothing_else_and_one_with_no_gear_of_its_kind_takes_nothing()
    {
        var db = Played();
        var wanted = new Dictionary<GearSlot, (string Item, FcsRecordType Type)>
        {
            [GearSlot.Weapons] = (Katana, FcsRecordType.Weapon),
            [GearSlot.Headgear] = (Helmet, FcsRecordType.Armour),
            [GearSlot.Shirts] = (Shirt, FcsRecordType.Armour),
            [GearSlot.Backpacks] = (Backpack, FcsRecordType.Container),
            [GearSlot.Belts] = (Lantern, FcsRecordType.Item),
        };
        var all = wanted.Values.Append((Bars, FcsRecordType.Item)).ToList();
        foreach (var slot in GearSlots.Lockers)
        {
            var machine = MachineData.From(db, db.Find(GearSlots.LockerId(slot)!)!)!;
            Assert.True(machine.IsStorage);
            foreach (var (item, type) in all)
            {
                bool belongs = wanted.TryGetValue(slot, out var own) && own.Item == item;
                Assert.True(belongs == machine.TakesByHand(item, type), $"{slot} {item} list [{string.Join(",", machine.StorageLimit)}]");
                Assert.True(belongs == machine.Accepts(item, type), $"{slot} {item} {machine.ItemTypeLimit} [{string.Join(",", machine.StorageLimit)}]");
            }
        }
    }

    [Fact]
    public void A_tombstone_costs_one_grave_marker_and_stores_nothing()
    {
        var db = Played();
        foreach (string id in Ids.Tombstones)
        {
            var build = BuildingBuildData.From(db.Find(id)!);

            Assert.Equal((Ids.GraveMarker, 1f), Assert.Single(build.Materials) is var m ? (m.Item, m.Required) : default);
            Assert.False(db.Find(id)!.GetBool("has inventory"));
            Assert.Empty(db.Find(id)!.GetReferences("functionality"));
        }
    }

    [Fact]
    public void The_marker_is_a_plain_item_not_a_building_material()
    {
        var marker = Played().Find(Ids.GraveMarker)!;

        Assert.Equal(FcsRecordType.Item, marker.Type);
        Assert.Equal(0, marker.GetInt("item function"));
        Assert.False(marker.GetBool("trade item"));
    }

    [Fact]
    public void Every_start_research_unlocks_every_building()
    {
        var db = Game();

        Assert.Equal([AfterlifeRecords.DefaultStart, "other-research"], AfterlifeRecords.StartResearch(db).Order(StringComparer.Ordinal));
    }
}
