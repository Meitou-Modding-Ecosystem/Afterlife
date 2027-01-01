# Afterlife

## Buildings

All are in the build menu from the start (every start research's `enable buildings`). Until the mod ships models of its own, the sarcophagus,
lockers and chest copy the look and cost of the game's Storage Chest, the tombstones the stone pile (Storage: Stones) and the grave marker a raw
stone.

| Building | Record | Storage |
| --- | --- | --- |
| Sarcophagus | `1-Afterlife.mod` | General storage, any item; offers the Undertaker job |
| Weapon, Headgear, Body armour, Shirt, Leg wear, Footwear, Belt and Backpack lockers | `3-Afterlife.mod` to `10-Afterlife.mod` | Resource storage (`2-Afterlife.mod`) listing only their kind of gear |
| Grave goods chest | `11-Afterlife.mod` | General storage, any item |
| Headstone, Grave slab, Memorial stone | `13-Afterlife.mod` to `15-Afterlife.mod` | None; built from one grave marker |

A locker's kind (`GearSlots.Of`): weapons and crossbows by record type; armour by its `slot` (hat, body, shirt, legs, boots); a CONTAINER worn on
the back as a backpack; anything with the belt slot. Its `limit inventory` lists every such item of every mod, filled in the late data pass (a kind no loaded mod has lists the locker itself, so it takes nothing), so
the game's haulers, the player's hand and Storage's hauling network all treat it as a storage for that gear and nothing else.

## Undertaker

The sarcophagus's right-click menu offers "Work as: Undertaker" (job 5900). The undertaker:

1. lifts the dead body nearest to it within the sarcophagus's outpost (its radius; 125 m for a sarcophagus in no outpost). Animals are left to
   the butchers. A body another undertaker has, or that could not be lifted in the last game hour, is skipped.
2. carries it to the sarcophagus and lays it down there.
3. prepares it for 20 minutes at Labouring 0 down to 1 minute at Labouring 100, in a straight line, counted in play at normal speed (11 game
   hours down to about 33 game minutes).
4. buries it (below) and looks for the next body.

What the undertaker is doing is not saved: after a load a body lying at the sarcophagus is lifted again and prepared from the start.

## Grave goods

At the burial everything the body wore and carried leaves it, contents of bags first, worn backpacks last. Each item goes to the first storage
with room, among the sarcophagus owner's finished buildings within 20 m of the sarcophagus:

1. the lockers of its kind, nearest first;
2. the grave goods chests, nearest first;
3. the sarcophagus itself.

A stack goes in as far as each has room. What none has room for is laid on the ground at the sarcophagus.

## Book of the dead

Each burial writes the person into the book of the dead (saved with the world, in the mod's sidecar): a number, the character's lasting id, name,
race, whether it was the player's, the game hour and every skill. The body is then removed from the world, and a grave marker goes into the
sarcophagus (else a storage with room, else the ground). The marker carries the mod's own mark `number|name` and is shown as
"Grave marker of <name>"; markers for different people never stack.

The book is there for a later ghost event (skilled dead returning at night to help with fighting or crafting); nothing reads it yet.

## Repopulate The Wasteland

A character RTW may know (one with a lasting id before the burial) has its name registered through `RepopulateApi.RegisterFamily` before the
body leaves the world, so RTW's My Lineage still names the buried relative. Found by reflection; without RTW nothing happens.

## Storage

The lockers and the grave goods chest are ordinary storages with item lists, so Storage's hauling network can pull from them and fill them
(within their lists) with no code shared between the mods.
