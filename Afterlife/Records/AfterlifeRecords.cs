using Afterlife.Burial;
using GutenStructure.Localisation;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Modding;

namespace Afterlife.Records;

/// <summary>
/// The mod's records (docs/afterlife.md "Buildings"), made in the data phase: the sarcophagus, a locker per <see cref="GearSlot"/>, the grave goods
/// chest, the grave marker item and the tombstones, all in the build menu from the start. Until the mod has models of its own they copy the look
/// of the game's storage chest (the tombstones its stone pile, the marker a raw stone) and its cost.
/// </summary>
public static class AfterlifeRecords
{
    /// <summary>
    /// The game's General storage functionality: any item.
    /// </summary>
    public const string GeneralStorage = "2950-gamedata.base";

    /// <summary>
    /// The game's Resource storage functionality (function 2), the only kind whose <c>limit inventory</c> the game reads.
    /// </summary>
    public const string ResourceStorage = "1518-gamedata.base";

    /// <summary>
    /// The <c>function</c> number of a resource storage.
    /// </summary>
    public const int ResourceStorageFunction = 2;

    /// <summary>
    /// The research every game starts with finished (<c>_Default Start</c>).
    /// </summary>
    public const string DefaultStart = "5359-gamedata.base";

    /// <summary>
    /// The game's Storage Chest, the storages' stand-in look.
    /// </summary>
    public const string ChestLook = "1459-gamedata.base";

    /// <summary>
    /// The game's stone pile (Storage: Stones), the tombstones' stand-in look.
    /// </summary>
    public const string StoneLook = "2938-gamedata.base";

    /// <summary>
    /// The game's Raw Stone, the grave marker's stand-in look.
    /// </summary>
    public const string MarkerLook = "1515-gamedata.base";

    /// <summary>
    /// The build menu category of the sarcophagus and the storages.
    /// </summary>
    public const string StorageCategory = "STORAGE";

    /// <summary>
    /// The build menu category of the tombstones.
    /// </summary>
    public const string TombstoneCategory = "EXTERIOR";

    /// <summary>
    /// The record types a locker may list.
    /// </summary>
    static readonly FcsRecordType[] GearTypes =
        [FcsRecordType.Item, FcsRecordType.Armour, FcsRecordType.Weapon, FcsRecordType.Crossbow, FcsRecordType.Container];

    /// <summary>
    /// The sarcophagus's build menu text.
    /// </summary>
    public static readonly string SarcophagusText = ModText.Mark("A stone sarcophagus where an undertaker prepares the dead for burial."
        + " Give a worker the Undertaker job here and they bring every body in the outpost to it. What the dead wore and carried goes into the"
        + " lockers and grave goods chests within 20 metres, and each burial leaves a grave marker.");

    /// <summary>
    /// A locker's build menu text.
    /// </summary>
    public static readonly string LockerText = ModText.Mark("A locker for the dead's {1}. An undertaker at a sarcophagus within 20 metres fills it first.");

    /// <summary>
    /// The grave goods chest's build menu text.
    /// </summary>
    public static readonly string ChestText = ModText.Mark("General storage for what the dead leave behind. An undertaker at a sarcophagus within"
        + " 20 metres puts here what has no locker of its own.");

    /// <summary>
    /// The tombstones' build menu text.
    /// </summary>
    public static readonly string TombstoneText = ModText.Mark("A tombstone raised from a grave marker.");

    /// <summary>
    /// The grave marker's description.
    /// </summary>
    public static readonly string MarkerText = ModText.Mark("A marker carved for one of the dead. Build a tombstone with it.");

    /// <summary>
    /// The names of the gear each locker keeps, by <see cref="GearSlot"/>, as the locker's text reads them.
    /// </summary>
    static readonly Dictionary<GearSlot, (string Name, string Gear)> Lockers = new()
    {
        [GearSlot.Weapons] = (ModText.Mark("Weapon locker"), ModText.Mark("weapons")),
        [GearSlot.Headgear] = (ModText.Mark("Headgear locker"), ModText.Mark("headgear")),
        [GearSlot.BodyArmour] = (ModText.Mark("Body armour locker"), ModText.Mark("body armour")),
        [GearSlot.Shirts] = (ModText.Mark("Shirt locker"), ModText.Mark("shirts")),
        [GearSlot.LegWear] = (ModText.Mark("Leg wear locker"), ModText.Mark("leg wear")),
        [GearSlot.Footwear] = (ModText.Mark("Footwear locker"), ModText.Mark("footwear")),
        [GearSlot.Belts] = (ModText.Mark("Belt locker"), ModText.Mark("belts")),
        [GearSlot.Backpacks] = (ModText.Mark("Backpack locker"), ModText.Mark("backpacks")),
    };

    /// <summary>
    /// The tombstones' names, by <see cref="Ids.Tombstones"/>.
    /// </summary>
    static readonly string[] TombstoneNames = [ModText.Mark("Headstone"), ModText.Mark("Grave slab"), ModText.Mark("Memorial stone")];

    /// <summary>
    /// Queues every record and its place in the build menu (each start research's edit lists the buildings, which the merge adds to its own). Nothing when the game has no storage building to copy.
    /// </summary>
    public static void Apply(ModDataContext context)
    {
        if (Build(context.Data) is not { Count: > 0 } records) return;

        foreach (var record in records) context.Apply(record);
        foreach (string research in StartResearch(context.Data))
            context.Edit(research).References["enable buildings"] = [.. Buildings.Select(b => new FcsReference(b, 0, 0, 0))];
    }

    /// <summary>
    /// Fills each locker's item list (<c>limit inventory</c>) with every item of its kind, from every mod: run in the late data pass, after every
    /// mod has made its items.
    /// </summary>
    public static void ApplyLate(ModDataContext context)
    {
        foreach (var (slot, items) in LockerItems(context.Data))
        {
            if (GearSlots.LockerId(slot) is not { } id || context.Data.Find(id) is null) continue;

            context.Edit(id).References["limit inventory"] = [.. LimitList(id, items).Select(item => new FcsReference(item, 0, 0, 0))];
        }
    }

    /// <summary>
    /// The <c>limit inventory</c> of locker <paramref name="locker"/> keeping <paramref name="items"/>: those, or, when the game has no item of its
    /// kind, the locker's own record, which is no item, so it takes nothing (a resource storage with an empty list would take any item).
    /// </summary>
    public static IReadOnlyList<string> LimitList(string locker, IReadOnlyList<string> items) => items.Count > 0 ? items : [locker];

    /// <summary>
    /// Every building the mod makes.
    /// </summary>
    public static IEnumerable<string> Buildings =>
        [Ids.Sarcophagus, Ids.GraveGoodsChest, .. GearSlots.Lockers.Select(s => GearSlots.LockerId(s)!), .. Ids.Tombstones];

    /// <summary>
    /// Every record the mod makes; empty when the game has no storage building to copy.
    /// </summary>
    public static List<FcsRecord> Build(GameDatabase game)
    {
        if (StorageLook(game) is not { } chest) return [];

        var stone = game.Find(StoneLook) is { Type: FcsRecordType.Building } pile ? pile : chest;
        return
        [
            LockerFunctionality(game),
            Storage(chest, Ids.Sarcophagus, ModText.Get("Sarcophagus"), ModText.Get(SarcophagusText), GeneralStorage),
            Storage(chest, Ids.GraveGoodsChest, ModText.Get("Grave goods chest"), ModText.Get(ChestText), GeneralStorage),
            .. Lockers.Select(l => Storage(chest, GearSlots.LockerId(l.Key)!, ModText.Get(l.Value.Name),
                ModText.Format(LockerText, ModText.Get(l.Value.Gear)), Ids.LockerFunction)),
            Marker(game),
            .. Ids.Tombstones.Select((id, k) => Tombstone(stone, id, ModText.Get(TombstoneNames[k]))),
        ];
    }

    /// <summary>
    /// The lockers' FUNCTIONALITY: the game's Resource storage (a plain one named so when the game has none), since the game reads a storage's
    /// item list only for a resource storage and lets any item into a general one.
    /// </summary>
    static FcsRecord LockerFunctionality(GameDatabase game)
    {
        var record = game.Find(ResourceStorage) is { } resource
            ? RecordKit.Copy(resource, Ids.LockerFunction, resource.Name)
            : RecordKit.New(Ids.LockerFunction, FcsRecordType.BuildingFunctionality, "Resource storage");
        record.RecordType = FcsRecordType.BuildingFunctionality;
        record.Ints["function"] = ResourceStorageFunction;
        return record;
    }

    /// <summary>
    /// A storage building copied from <paramref name="look"/> with <paramref name="functionality"/>, taking any item type (a locker's list then
    /// narrows it), in the Storage build menu.
    /// </summary>
    static FcsRecord Storage(GameRecord look, string id, string name, string text, string functionality)
    {
        var record = RecordKit.Copy(look, id, name, "functionality", "upgrades to", "produces", "limit inventory");
        RecordKit.Links(record, "functionality", (functionality, 0, 0));
        record.Bools["has inventory"] = true;
        record.Bools["creates player town"] = true;
        record.Ints["itemtype limit"] = (int)FcsRecordType.Item;
        record.Strings["building category"] = StorageCategory;
        record.Strings["building group"] = "";
        record.Strings["Description"] = text;
        return record;
    }

    /// <summary>
    /// A tombstone copied from <paramref name="look"/>: no storage, no work, built from one grave marker.
    /// </summary>
    static FcsRecord Tombstone(GameRecord look, string id, string name)
    {
        var record = RecordKit.Copy(look, id, name, "functionality", "upgrades to", "produces", "limit inventory", "construction");
        record.Bools["has inventory"] = false;
        record.Bools["creates player town"] = true;
        record.Ints["max operators"] = -1;
        record.Ints["build materials"] = 0;
        record.Strings["building category"] = TombstoneCategory;
        record.Strings["building group"] = "";
        record.Strings["Description"] = ModText.Get(TombstoneText);
        RecordKit.Links(record, "construction", (Ids.GraveMarker, 1, 0));
        return record;
    }

    /// <summary>
    /// The grave marker ITEM: the raw stone's look and size, no use of its own; a plain item when the game has no raw stone.
    /// </summary>
    static FcsRecord Marker(GameDatabase game)
    {
        var record = game.Find(MarkerLook) is { Type: FcsRecordType.Item } stone
            ? RecordKit.Copy(stone, Ids.GraveMarker, ModText.Get("Grave marker"), "ingredients", "produces")
            : RecordKit.New(Ids.GraveMarker, FcsRecordType.Item, ModText.Get("Grave marker"));
        record.RecordType = FcsRecordType.Item;
        record.Ints["item function"] = 0;
        record.Bools["trade item"] = false;
        record.Strings["description"] = ModText.Get(MarkerText);
        return record;
    }

    /// <summary>
    /// The storages' look: the game's Storage Chest, else the first General storage BUILDING by string id; null for neither.
    /// </summary>
    public static GameRecord? StorageLook(GameDatabase game) =>
        game.Find(ChestLook) is { Type: FcsRecordType.Building } chest
            ? chest
            : game.OfType(FcsRecordType.Building)
                .Where(b => b.GetReferences("functionality").Any(f => f.TargetStringId == GeneralStorage))
                .OrderBy(b => b.StringId, StringComparer.Ordinal)
                .FirstOrDefault();

    /// <summary>
    /// Every item record of each locker's kind, in string id order.
    /// </summary>
    public static Dictionary<GearSlot, List<string>> LockerItems(GameDatabase game)
    {
        var lists = GearSlots.Lockers.ToDictionary(s => s, _ => new List<string>());
        foreach (var type in GearTypes)
            foreach (var record in game.OfType(type))
                if (lists.TryGetValue(GearSlots.Of(type, record.GetInt("slot", (int)Meitou.Data.Characters.AttachSlot.None)), out var list))
                    list.Add(record.StringId);

        foreach (var list in lists.Values) list.Sort(StringComparer.Ordinal);
        return lists;
    }

    /// <summary>
    /// Every RESEARCH a new game can start with: <c>_Default Start</c> and each research a start lists, in string id order.
    /// </summary>
    public static List<string> StartResearch(GameDatabase game) =>
    [
        .. game.OfType(FcsRecordType.NewGameStartoff)
            .SelectMany(start => start.GetReferences("research"))
            .Select(link => link.TargetStringId)
            .Append(DefaultStart)
            .Distinct(StringComparer.Ordinal)
            .Where(id => game.Find(id) is { Type: FcsRecordType.Research })
            .Order(StringComparer.Ordinal),
    ];
}
