using Afterlife.Burial;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Simulation;

namespace Afterlife.Tests;

/// <summary>
/// The pure rules: how long a preparation takes, which locker an item belongs in, and the order the storages are tried in.
/// </summary>
public sealed class RulesTests
{
    [Fact]
    public void Preparing_takes_twenty_minutes_unskilled_and_one_minute_at_labouring_100()
    {
        Assert.Equal(20, Processing.Minutes(0), 6);
        Assert.Equal(1, Processing.Minutes(100), 6);
        Assert.Equal(20 * 60 / World.SecondsPerGameHour, Processing.GameHours(0), 6);
    }

    [Fact]
    public void More_labouring_never_takes_longer_and_the_skill_is_clamped()
    {
        for (int s = 1; s <= 100; s++) Assert.True(Processing.Minutes(s) <= Processing.Minutes(s - 1));

        Assert.Equal(Processing.Minutes(100), Processing.Minutes(250));
        Assert.Equal(Processing.Minutes(0), Processing.Minutes(-5));
        Assert.Equal(Processing.Minutes(0), Processing.Minutes(float.NaN));
    }

    [Theory]
    [InlineData(FcsRecordType.Weapon, (int)AttachSlot.Weapon, GearSlot.Weapons)]
    [InlineData(FcsRecordType.Crossbow, (int)AttachSlot.None, GearSlot.Weapons)]
    [InlineData(FcsRecordType.Armour, (int)AttachSlot.Hat, GearSlot.Headgear)]
    [InlineData(FcsRecordType.Armour, (int)AttachSlot.Body, GearSlot.BodyArmour)]
    [InlineData(FcsRecordType.Armour, (int)AttachSlot.Shirt, GearSlot.Shirts)]
    [InlineData(FcsRecordType.Armour, (int)AttachSlot.Legs, GearSlot.LegWear)]
    [InlineData(FcsRecordType.Armour, (int)AttachSlot.Boots, GearSlot.Footwear)]
    [InlineData(FcsRecordType.Item, (int)AttachSlot.Belt, GearSlot.Belts)]
    [InlineData(FcsRecordType.Container, (int)AttachSlot.Backpack, GearSlot.Backpacks)]
    [InlineData(FcsRecordType.Container, (int)AttachSlot.None, GearSlot.General)]
    [InlineData(FcsRecordType.Item, (int)AttachSlot.None, GearSlot.General)]
    [InlineData(FcsRecordType.Item, (int)AttachSlot.Backpack, GearSlot.General)]
    [InlineData(FcsRecordType.Armour, (int)AttachSlot.Gloves, GearSlot.General)]
    public void Each_item_goes_to_the_locker_of_its_kind(FcsRecordType type, int attach, GearSlot expected) =>
        Assert.Equal(expected, GearSlots.Of(type, attach));

    [Fact]
    public void Every_kind_has_its_own_locker_record_and_general_has_none()
    {
        var ids = GearSlots.Lockers.Select(GearSlots.LockerId).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Null(GearSlots.LockerId(GearSlot.General));
        foreach (var slot in GearSlots.Lockers) Assert.Equal(slot, GearSlots.OfLocker(GearSlots.LockerId(slot)!));
        Assert.DoesNotContain(Records.Ids.Sarcophagus, ids);
        Assert.DoesNotContain(Records.Ids.GraveGoodsChest, ids);
        Assert.DoesNotContain(Records.Ids.GraveMarker, ids);
        Assert.Empty(ids.Intersect(Records.Ids.Tombstones));
    }

    [Fact]
    public void Gear_tries_its_lockers_nearest_first_then_the_chests_then_the_sarcophagus()
    {
        StorageSpot[] spots =
        [
            new("sarc", StorageKind.Sarcophagus, GearSlot.General, 0),
            new("chest far", StorageKind.Chest, GearSlot.General, 150),
            new("boots", StorageKind.Locker, GearSlot.Footwear, 20),
            new("weapons far", StorageKind.Locker, GearSlot.Weapons, 180),
            new("chest near", StorageKind.Chest, GearSlot.General, 40),
            new("weapons near", StorageKind.Locker, GearSlot.Weapons, 60),
            new("weapons out of reach", StorageKind.Locker, GearSlot.Weapons, GraveGoods.Reach + 1),
        ];

        Assert.Equal(["weapons near", "weapons far", "chest near", "chest far", "sarc"], GraveGoods.Order(GearSlot.Weapons, spots).Select(s => s.Site));
        Assert.Equal(["chest near", "chest far", "sarc"], GraveGoods.Order(GearSlot.General, spots).Select(s => s.Site));
        Assert.Equal(["chest near", "chest far", "sarc"], GraveGoods.Order(GearSlot.Headgear, spots).Select(s => s.Site));
    }

    [Fact]
    public void The_reach_is_twenty_metres()
    {
        Assert.Equal(200, GraveGoods.Reach);
    }
}
