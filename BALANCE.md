# Item balance: Subnautica and Below Zero

This tuning preserves useful QoL while retaining oxygen, energy and inventory
planning. Stages below describe expected resource routes, not enforced story
milestones: experienced players can reach materials early or find supplied items.
Scanner ranges, scan requirements, Stasis Rifle availability, Seatruck charging
output and backpack row bonuses are unchanged in this pass.

## Combined defaults

| Setting | Previous | Revised, both games |
|---|---:|---:|
| Free inventory columns | 1 | 0 |
| Maximum stack | 10 | 5 |
| Merged tank oxygen, MK1/MK2/MK3/Lightweight | 360/450/540/540 | 270/360/450/450 |
| Hyper Battery / Power Cell | 1500/3000 | 1000/2000 |
| Surface/interior oxygen refill | 120/s | 60/s |
| Automatically refill spare inventory tanks | On | Off |

Resource and consumable stacking remain enabled, including first aid kits.
Backpacks still add 1/2/3 rows and only the highest equipped tier applies.
With no free extra column, additional capacity is earned through equipment.
Spare tanks must be equipped to refill unless the player enables inventory refill.
Hyper remains twice ion capacity rather than three times; Reinforced stays 250/500.

Existing serialized config choices are retained. These are defaults for fresh
configs or settings reset to default; there is no automatic migration that can
mistake an intentional custom setting for an old default. To opt an existing
config into this balance, set the values above, tank percentages to 75/100/125/125,
and the game-specific jet settings below. Keep all other settings as preferred.
Recipe changes apply after restart; custom item IDs remain unchanged. Existing
crafted items are not removed. Merged tanks now reconcile their capacity on load,
equip and settings changes. Remaining oxygen is clamped to the configured capacity;
partially used tanks retain their remaining supply and are never refilled by a
capacity increase. Prefabs also read current settings rather than startup values.
Item descriptions use equipment prose; the native secondary tooltip displays
remaining oxygen independently of the description.

## Recipes and progression

Quantities are per item. Each upgrade consumes the listed predecessor.
Ruby is `AluminumOxide`; Synthetic Fibers is `AramidFibers` in the code.

| Item | Subnautica recipe | Below Zero recipe |
|---|---|---|
| Small Backpack | 2 Titanium + Fiber Mesh + Silicone Rubber | Same |
| Medium Backpack | Small + Titanium + Advanced Wiring Kit + Lithium | Small + Titanium + Wiring Kit + Diamond + Lithium |
| Large Backpack | Medium + Synthetic Fibers + Polyaniline + Enameled Glass | Same |
| Merged Tank MK1 | 2 Ultra High Capacity Tanks + Wiring Kit | Same |
| Merged Tank MK2 | MK1 + Advanced Wiring Kit + Magnetite | MK1 + Advanced Wiring Kit + 2 Ruby |
| Merged Tank MK3 | MK2 + Polyaniline + 2 Nickel | Same |
| Lightweight Merged Tank | MK3 + 2 Aerogel + Kyanite + Polyaniline | Same |
| Reinforced Battery | Battery + 2 Ruby + Magnetite + Wiring Kit | Battery + Ruby + Diamond + Wiring Kit |
| Reinforced Power Cell | Power Cell + 2 Ruby + Magnetite + Wiring Kit | Power Cell + 2 Ruby + Diamond + Wiring Kit |
| Hyper Battery | Ion Battery + 2 Magnetite + Kyanite + Advanced Wiring Kit | Ion Battery + Nickel + Kyanite + Advanced Wiring Kit |
| Hyper Power Cell | Ion Power Cell + 2 Magnetite + Kyanite + Advanced Wiring Kit | Ion Power Cell + Nickel + Kyanite + Advanced Wiring Kit |
| Jump Jet MK2 | Native Jump Jets + 2 Crystalline Sulfur + Kyanite + 2 Titanium | Native Jump Jets + 2 Nickel + Ruby + 2 Titanium |
| Sonar module | Copper Wire + 2 Magnetite | Copper Wire + Magnetite + Ruby |
| Teleport Efficiency MK1 | Advanced Wiring Kit + Magnetite + Silicone Rubber | Same |
| Teleport Efficiency MK2 | MK1 + 2 Nickel + Aerogel | Same |
| Teleport Efficiency MK3 | MK2 + Polyaniline + Kyanite | Same |

MK1 tanks now unlock from `HighCapacityTank`, the Ultra High Capacity Tank in
both games. `PlasteelTank` is the Lightweight High Capacity Tank and is cut content
in BZ. Both the unlock and the donor ingredient have been replaced. The oxygen
calculation explicitly uses two 180-oxygen Ultra tanks; the initial 75% conversion
trades some combined oxygen for wearing one tank and avoiding a spare's inventory
footprint. MK2 restores the donors' combined capacity; MK3 adds compression; the
last tier removes the movement penalty without adding oxygen.

Large backpacks now reward advanced textile/chemical exploration before Kyanite.
MK3 tanks reward Nickel; the lightweight variant remains a deep-resource capstone.
Hyper batteries, teleport beacons and BZ thermal charging retain Kyanite. Moving
efficiency MK2 to Nickel reduces repeated Kyanite collection, but is not a new
unlock stage: the beacon itself already requires Kyanite. Efficiency chips remain
optional economic upgrades rather than separate story milestones.

The shared Subnautica sonar uses the original Seamoth recipe. Below Zero swaps
one Magnetite for Ruby so the module keeps a specialized material cost without
requiring two of the scarcer ore.

## Why Below Zero ingredients differ

**Magnetite:** SN has a relatively direct Jellyshroom Cave collection route.
BZ has land veins, scarce Deep Lilypads samples and deep cave sources. Repeatedly
charging Magnetite for every battery and intermediate tank makes a broadly useful
midgame system depend on a disproportionate search detour. BZ endurance recipes
therefore use Ruby/Diamond or Nickel. Magnetite stays in scanner recipes, Stasis
and efficiency MK1, where a specialized acquisition cost is defensible. The
scanner's HUD-chip ingredient also has its own native material cost.
Sources: [SN Magnetite](https://subnautica.fandom.com/wiki/Magnetite_%28Subnautica%29),
[BZ Magnetite](https://subnautica.fandom.com/wiki/Magnetite_%28Below_Zero%29).

**Ruby and Diamond:** Ruby is available on several BZ underwater routes and has
large deposits at Koppa. It fits Reinforced equipment and the middle tank tier
better than another Magnetite requirement. The power cell still costs two Rubies
versus the tool battery's one, acknowledging its larger absolute energy gain.
Diamond gives a second ordinary exploration material without adding another
electronics chain. These are accessible intermediate costs, not strict deep gates.
Source: [BZ Ruby](https://subnautica.fandom.com/wiki/Ruby_%28Below_Zero%29).

**Nickel:** BZ Nickel can be obtained around Lilypads Crevice/Deep Lilypads as well
as the deeper caves. It must not be treated as equivalent to a Kyanite gate.
That earlier availability is intentional for MK3 tanks and Jump Jet MK2; Hyper
still requires Kyanite even though its auxiliary Magnetite cost becomes Nickel.
Source: [BZ Nickel](https://subnautica.fandom.com/wiki/Nickel_Ore_%28Below_Zero%29).

**Synthetic Fibers and Polyaniline:** BZ Fibers follow Spiral Plant discovery
and use the game's native recipe; BZ Polyaniline follows Flowering Spores rather
than SN's Deep Shroom route. The Large Backpack therefore asks the player to
explore advanced-material routes before entering the Kyanite endgame. This is an
earned earlier upgrade rather than a free removal of its deep-resource cost.
Sources: [BZ Synthetic Fibers](https://subnautica.fandom.com/wiki/Synthetic_Fibers_%28Below_Zero%29),
[BZ Polyaniline](https://subnautica.fandom.com/wiki/Polyaniline_%28Below_Zero%29).

**Kyanite:** BZ places it in Crystal Caves/Fabricator Caverns, so it is retained
for selected capstones. Making every advanced item require it leaves too many
upgrades unavailable until their main exploration utility has passed.
Source: [BZ Kyanite](https://subnautica.fandom.com/wiki/Kyanite_%28Below_Zero%29).

**Enameled Glass:** BZ's native recipe uses Glass, Lead and Diamond instead of
SN's Glass and Stalker Tooth. It already carries a different mineral burden even
when the mod's ingredient name is identical. Keep one unit on Large Backpack and
Solar Charger; adding more glass or a separate Lead surcharge would duplicate
that cost. Source: [BZ recipe comparison](https://www.nexusmods.com/subnautica/mods/1152).

**Other BZ items reviewed:** Solar charging's Advanced Wiring Kit + Enameled Glass
already has a meaningful electronics/construction bill; keep it. Thermal's
2 Kyanite + 2 Polyaniline + Wiring Kit is appropriate for a late deep-recovery
module. Stasis retains its original recipe and compound blueprint prerequisite.
Mobile scanners retain the HUD Chip + Magnetite + Advanced Wiring Kit recipe:
this remains expensive in BZ, but it buys a particularly strong discovery tool.
Teleport beacons retain their expensive per-endpoint recipe and remain disabled
by default. None of those systems needs an additional generic material surcharge.

## Jump Jet MK2

| Relative to native upgraded jets | SN | BZ |
|---|---:|---:|
| Hover force | 120% | 130% |
| Jump impulse | 140% | 140% |
| Air control | 150% | 150% |
| Thrust-meter consumption | 175% | 150% |

SN keeps its Kyanite recipe because passive Speed modules also increase jet
force. BZ has no such modules, so MK2 gets more standalone lift, a lower endurance
penalty and an earlier Nickel/Ruby recipe. It still consumes native Jump Jets and
occupies a module slot. Duplicate MK2 modules do not multiply the effect.
These are force and meter parameters, not measured ascent height or flight time.

## Validation and remaining playtesting

Build both targets with `DeployToGame=false`. Run `tests/ItemBalance.Tests.ps1`
with and without `-BelowZero`; it executes production recipe registration,
checks predecessor consumption/unlocks, BZ cut-content exclusion, resource gates,
oxygen math, option reset defaults and retained custom percentage semantics.
Run `tests/MergedTankCapacity.Tests.ps1` for both targets to cover loading old
540-oxygen supplies, equipped and unequipped tanks, runtime decreases/increases,
partial/empty supplies, initialization sentinels and untouched vanilla sources.
Run localization checks for both targets and the stacking/filtration harnesses.

In game, verify normal Survival blueprint discovery, actual recipe availability,
crafted and saved tank oxygen, refill behavior, jet ascent/recovery both with and
without SN Speed modules, and resource collection across a fresh BZ playthrough.
Balance conclusions are design judgments based on resource access, not measured
completion-time or scarcity statistics.
