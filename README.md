## Inferius Quality of Life

Modularni QoL balicek pro Subnauticu. Jeden mod obsahuje vsechna zlepseni nize - kazde je konfigurovatelne v hlavnim menu (Options -> Mods -> Inferius Quality of Life) a lze zapinat/vypinat samostatne.

Balance defaults and game-specific recipes: [BALANCE.md](BALANCE.md). Existing saved config values are retained; the new defaults apply to fresh or reset settings.

## Featury

| Feature | Co dela |
|-|-|
| **Stasis rifle (Below Zero)** | Restores BZ's native rifle and stasis field with the eight original Subnautica arm-animation clips restored into Robin's controller, plus the original illumination mask to prevent a white glowing model. Unlocks after learning both the Modification Station and Parallel Processing Unit blueprints, including existing saves. Fabricator: Personal → Tools. Original SN recipe: 1 computer chip, 1 battery, 2 magnetite, 1 titanium; five seconds, 2x2 inventory size. Enabled by default; changing the option requires a restart. Also available in Creative. |
| **Aquarium breeding (Subnautica + Below Zero)** | Small aquariums and both tanks in Below Zero's Seatruck Aquarium Module breed one offspring per same-species pair at a configurable interval, staggered by species, while space is available. Seatruck pairs must share the same side; each side supports eight fish. Default: 20 game minutes (one game day), matching the base Alien Containment egg hatch duration verified in both games. Slider: 5–100 game minutes in steps of 5; toggle and interval apply at runtime. Original Aquarium Breeding 1.0.0 has no options; its standalone plugin takes precedence if installed. Alien Containment breeding is unchanged. |
| **Locker resize** | Zvetsi vanilla Locker, Wall Locker, Cyclops vestavene lockery a dalsi storage na konfigurovatelnou velikost (default 6x8 / 4x5). Runtime - zmena v Options ihned vidi ve hre. |
| **Visible locker interiors** | Plne vanilla Lockery zobrazuji vizualni kopie ulozenych predmetu uvnitr. Pouziva jen renderer-only klony; stack zustava jeden vizualni predmet. |
| **Unlimited table coral harvesting (Below Zero)** | Knife Shelf Coral or Coral Bridges for one Table Coral Sample per hit. Unlimited harvests with no damage, depletion, bleaching or final state. Enabled by default; toggle in Options. Full inventory drops the sample into the world. |
| **Renewable ion cubes (Below Zero)** | The western Arctic Spires deposit near `-1412, 51, 154` regrows two game minutes after being fully mined with a Prawn Suit Drill Arm. The deposit returns on your first visit if it was already mined in an existing save. Enabled by default. Change the toggle in Options and reload your save to apply it. |
| **Seatruck charging modules (Below Zero)** | Seatruck Solar Charger Module and Seatruck Thermal Reactor Module passively recharge installed power cells. Solar defaults to at most 1 energy/s and fades to zero at 200 m. Thermal uses the Cyclops temperature curve from 30 to 60 C, capped at 0.5 energy/s by default. Each type does not stack; both types can work together using two upgrade slots. |
| **Inventory resize** | Pridava konfigurovatelny pocet radku/sloupcu do inventare hrace. Runtime update. |
| **Batohy (3 tiery)** | Osazuji se do Chip slotu, kazdy tier pridava N radku extra. Progressive recipe chain. |
| **Seamoth Turbo (3 tiery)** | Upgrade modul pro Seamoth. Sprint key + modul = boost rychlosti s vyssi spotrebou. Surface falloff, Power Upgrade Module discount. |
| **Prawn Suit Speed (3 tiery)** | Pasivni upgrade moduly pro Exosuit/Prawn. Zvysuji forward force a jump-jet force bez sprint/turbo aktivace, ale zvysuji engine drain. Bonusy osazenych modulu se scitaji. |
| **Prawn Suit Jump Jet Upgrade MK2** | Upgrade after vanilla Jump Jets. SN: 120% hover / 175% thrust drain, Kyanite gate; BZ: 130% hover / 150% drain, Nickel + Ruby gate. Both: 140% impulse, 150% air control. |
| **Merged Tanks (4 tiery)** | T1 consumes two Ultra High Capacity Tanks in both games. Default oxygen: 270/360/450/450. Sequential upgrades; T4 removes the swim penalty. |
| **Reinforced + Hyper baterie** | Nove tiery baterii/power cellu s vyssi kapacitou (default 250/500 mid, 1000/2000 endgame). |
| **Teleport Beacon** | Late-game buildable teleport zarizeni odemcene po Nuclear Reactor blueprintu. UI menu s pojmenovanim, vyberem cile, vzdalenosti, cenou. 3 efficiency chipy pro snizeni energy cost. Model klonovany z Power Transmitteru. |
| **Locker Mover** *(od v0.2.0)* | Stehovani plnych skrini. Zamer na Locker/Wall Locker/Waterproof Locker/Carryall + stisk klavesy (default `G`) -> obsah do clipboardu. Stara skrin prazdna = deconstruct bezne. Opakovany stisk na nove prazdne skrini stejneho typu = obsah se presype zpet. Single-slot, in-memory (v1 neperzistuje pres save/quit). |
| **AutoCraft** *(od v0.3.0, port EasyCraft)* | Fabricator/Workbench/Modification Station/Habitat Builder cerpaji suroviny z okolnich skrini (default Range 100m, konfigurovatelne 50-500m). Rekurzivni auto-craft chybejicich sub-ingredienci (hloubka 5). Lepsi ingredient tooltipy s aktualnim pockem. Shift+klik = x5 batch, Ctrl+klik = x10 batch. Craft speed slider 50-500% (zrychleni = vyssi spotreba). Return surplus do inventare nebo Auto-sorter lockeru. |
| **Oxygen Auto-Refill** *(od v0.3.0)* | Rychlejsi doplneni O2 tanku pri vynoru nad hladinu nebo v moonpoolu/habitatu. Konfigurovatelna rate (vanilla 30/s, default 60/s). Toggle pro refill vsech lahvi v inventari (ne jen equipnute). |
| **Inventory Viewer** *(od v0.4.1)* | Aggregate prehled napric inventarem + okolnimi skrinemi. Hotkey toggle (default `I`). Filter, count per TechType, count containeru. Iteruje i inactive Carryally drzene v inventari. |
| **Scanner Room drillables + Time Capsules** | Integrace DrillableScan: skenerova mistnost rozlisuje male sbiratelne suroviny od 14 velkych vrtatelnych lozisek, vcetne Kyanite, a umi vyhledavat Time Capsules. |
| **Mobile Resource Scanner** | Equipnutelny Chip pro mobilni resource tracking. S drzenym Scannerem otevri menu pres konfigurovatelny mod input (default Q), vyber resource, pak drz v ruce nabity Scanner - HUD tracker skenuje kolem hrace a spotrebovava baterii Scanneru. Vehicle modul funguje v Seamoth/Prawn v SN; v BZ stejny modul funguje v Seatruck/Prawn. |

## Detekce konfliktu

Dynamic Scanner Blips 1.1.2 is integrated and enabled by default. Its original
controls remain under Options > Graphics: minimum blip size 20% (10–70%), minimum
size distance 100 m (50–200 m), far opacity 70% (10–100%), and distance labels on.
Size decreases linearly with camera distance; at or beyond the threshold labels
are hidden and far opacity applies. The original opacity slider reset is 50%.
Existing `Graphics/Blips*` settings are retained. The feature toggle is under
Options > Mods > Inferius Quality of Life and requires restarting the game.
Remove/disable `DynamicScannerBlips.dll` to use the integrated port; if the
standalone plugin is present it takes precedence. `qol_status` reports ownership.

Portable scanner tracking state is scoped to each HUD tracker and released on
destruction. Handheld/vehicle/resource changes request one refresh; accumulated
targets remain during the configured linger period, after which Scanner Room
tracking resumes at vanilla's ten-second interval. Normal HUD updates and camera
or collection callbacks do not consume additional scan energy. Source checks
are shared within each frame, and target sorting reuses buffers and precomputes
discovery order before comparisons. Scanner defaults and Dynamic Blips visuals
remain unchanged.

Dynamic Blips caches renderers and localized resource names per tracker, and
only rebuilds labels when their displayed resource, rounded distance, language
or Show Distance option changes. Pooled labels overwritten by vanilla are
restored from cached text. Size still follows exact distance every frame, with
the original threshold and opacity behavior. Caches are released on tracker
destruction. `tests/DynamicScannerBlips.Tests.ps1` (also with `-BelowZero`) checks
visual-state parity, label reuse and allocations in a game-substitute harness.

Run `pwsh -File tests/ScannerIntegration.Tests.ps1` and the same command with
`-BelowZero` for combined scanner/Dynamic Blips tests and a comparative target
sorting microbenchmark. These use Unity/game substitutes; in-game frame times
and visuals still require testing in each game.

All submod text uses the existing flat `LanguageFiles/*.json` format: item IDs
for names, `Tooltip_<ClassId>` keys for descriptions, and namespaced keys for
custom UI, prompts, warnings and console output. Nautilus option labels and
tooltips retain their existing literal keys. File translations are reapplied
after item registration so English prefab defaults cannot overwrite them.
Optional `<Language>.BelowZero.json` or `<Language>.Subnautica.json` files
override base language entries for that game, using the same keys and format.
Run `pwsh -File tests/Localization.Tests.ps1` (also with `-BelowZero`) to verify
all 27 custom item names/tooltips, option labels/tooltips, referenced UI keys,
English/Czech format placeholders, target overrides and registration order.

Seatruck charging is integrated from SeatruckThermalAndSolar. Disable/remove
`Seatruck_Solar.dll` and `Seatruck_Thermal.dll` when migrating. Original prefab
IDs (`SeatruckSolar`, `SeatruckThermal`) are retained for existing items. If a
standalone plugin is still installed, it owns its matching module and charging;
Inferius skips that module to prevent duplicate registration and energy gain.
`qol_status` reports external ownership. Inferius charging options apply only to
modules owned by Inferius; toggles/rate sliders take effect immediately. Turning
charging off keeps saved items and recipes available.

Both recipes unlock with the Seatruck and appear under Fabricator > Upgrades >
Seatruck Upgrades. Solar costs 1 Advanced Wiring Kit + 1 Enameled Glass. Thermal
costs 2 Kyanite + 2 Polyaniline + 1 Wiring Kit, retaining a late-game resource
gate. Both craft in 5 seconds and use passive upgrade slots. At default rates,
400 empty power-cell capacity takes at least 400 seconds with solar or 800
seconds with thermal to refill under ideal conditions (before vehicle power
use). Thermal matches the Cyclops percentage recharge rate with standard cells;
larger modded/ion cells take proportionally longer. Options allow
0–200% output per charger. Charging follows simulation time and pauses with the game.

Pri startu detekujeme nainstalovane mody:
- `RamunesCustomizedStorage` -> vlastni locker resize se nezapne (kompatibilita)
- `VisibleLockerInterior` -> vlastni viditelne interiery se nezapnou (zabrani duplicitnim vizualum)
- `AdvancedInventory` -> vlastni scrollable container se nezapne
- `BagEquipment` -> vlastni batohy se nezapnou
- `SlotExtender` -> detekovany, batohy mohou vyuzit extra Chip sloty

## Konzoleove prikazy (`~` konzole)

- `qol_status` - prehled vsech featur + stav detekce
- `qol_log_level <None|Info|Debug|Trace>` - runtime zmena verbosity
- `qol_apply` - force reapply config (inventory)
- Dalsi `qol_*` prikazy pro diagnostiku

## Bezpecny uninstall

Pred odebranim modu uloz hru v bezpecnem stavu a ujisti se, ze nemas rozpracovane dočasne akce (napr. Locker Mover clipboard).

## Konfigurace

**V Options menu**: kazda feature ma vlastni sekci s tooglem enabled + slidery. Zmeny se ukladaji do `BepInEx/config/InferiusQoL/config.json` a aplikuji runtime.

**Extra JSON soubory** v `BepInEx/plugins/InferiusQoL/`:
- `beacons.json` - perzistentni beacon data (jmena, efficiency tier) (auto-generovany).
- `LanguageFiles/English.json`, `Czech.json` - lokalizacni soubory.

## Lokalizace

Subnautica podporuje vice jazyku. Vsechny texty modu (nazvy itemu, tooltipy, konzoleove hlasky) jsou dostupne v Angličtine a Češtine. Dalsi jazyky muzou byt pridany vytvorenim noveho JSON souboru v `LanguageFiles/`.

## Zavislosti

- Subnautica nebo Subnautica: Below Zero
- BepInEx 5.x
- Nautilus (ex-SMLHelper 2.x)

## Podpora Below Zero

Repository ma samostatne build targety `Subnautica` a `BelowZero`. Kazdy target
pouziva vlastni game assemblies; build uz nikdy nepouzije publicized
`Assembly-CSharp` z druhe hry. BepInEx a Nautilus musi byt nainstalovane pro
konkretni hru, nebo jejich odpovidajici compile-time cesty musi byt predane pres
`BepInExCoreDir` a `NautilusPath`.

V Below Zero jsou zapnute obecne featury vcetne Inventory Stackingu, Scrollable
Inventory, batohu, Tank Welderu a Mobile Resource Scanneru. Scanner ma nativni
jeden spolecny modul pro Seatruck i Prawn; BZ input pouziva vanilla bind pro Deconstruct (default
Q), kdyz je Scanner v ruce. Time Capsules jsou automaticky vynechane.

Sonar je v BZ spolecny pro Seatruck a Prawn, v SN pro Seamoth a Prawn.
V Below Zero zustavaji vypnute Seamoth Turbo a Prawn Speed.
`qol_status` vzdy zobrazi efektivni stav pro prave
bezici hru.

### Build

```powershell
dotnet build .\InferiusQoLMod.sln -c Subnautica -p:DeployToGame=false
dotnet build .\InferiusQoLMod.sln -c BelowZero -p:DeployToGame=false
```

Pro deploy zmen `DeployToGame` na `true`. Deploy se zastavi s citelnou chybou,
pokud v cilove hre chybi BepInEx nebo Nautilus; pouha existence prazdne
`BepInEx\plugins` slozky nestaci.

## Source Code

| Component | File |
|-|-|
| Plugin entry point | [Plugin.cs](InferiusQoL/Plugin.cs) |
| Config | [InferiusConfig.cs](InferiusQoL/Config/InferiusConfig.cs) |
| Locker resize | [LockerResizePatch.cs](InferiusQoL/Features/LockerResize/LockerResizePatch.cs) |
| Inventory resize | [InventoryResizePatch.cs](InferiusQoL/Features/InventoryResize/InventoryResizePatch.cs) |
| Batohy | [BackpackItems.cs](InferiusQoL/Features/Backpacks/BackpackItems.cs) |
| Seamoth Turbo | [SeamothTurboItems.cs](InferiusQoL/Features/SeamothTurbo/SeamothTurboItems.cs), [SeamothTurboPatch.cs](InferiusQoL/Features/SeamothTurbo/SeamothTurboPatch.cs) |
| Prawn Suit Speed | [ExosuitSpeedItems.cs](InferiusQoL/Features/ExosuitSpeed/ExosuitSpeedItems.cs), [ExosuitSpeedPatch.cs](InferiusQoL/Features/ExosuitSpeed/ExosuitSpeedPatch.cs) |
| Prawn Suit Jump Jet Upgrade MK2 | [ExosuitJumpJetModule.cs](InferiusQoL/Features/ExosuitSpeed/ExosuitJumpJetModule.cs), [ExosuitJumpJetPatch.cs](InferiusQoL/Features/ExosuitSpeed/ExosuitJumpJetPatch.cs) |
| Merged Tanks | [TankWelderItems.cs](InferiusQoL/Features/TankWelder/TankWelderItems.cs) |
| Baterie | [BatteryItems.cs](InferiusQoL/Features/Batteries/BatteryItems.cs) |
| Teleport Beacon | [TeleportBeaconItem.cs](InferiusQoL/Features/TeleportBeacon/TeleportBeaconItem.cs), [TeleportBeaconBehavior.cs](InferiusQoL/Features/TeleportBeacon/TeleportBeaconBehavior.cs) |
| Locker Mover | [LockerMoverFeature.cs](InferiusQoL/Features/LockerMover/LockerMoverFeature.cs), [LockerMoverManager.cs](InferiusQoL/Features/LockerMover/LockerMoverManager.cs), [LockerMoverClipboard.cs](InferiusQoL/Features/LockerMover/LockerMoverClipboard.cs) |
| AutoCraft | [AutoCraftMain.cs](InferiusQoL/Features/AutoCraft/AutoCraftMain.cs), [AutoCraftPatches.cs](InferiusQoL/Features/AutoCraft/AutoCraftPatches.cs), [ClosestItemContainers.cs](InferiusQoL/Features/AutoCraft/ClosestItemContainers.cs), [ClosestFabricators.cs](InferiusQoL/Features/AutoCraft/ClosestFabricators.cs) |
| Oxygen Refill | [OxygenRefillPatch.cs](InferiusQoL/Features/OxygenRefill/OxygenRefillPatch.cs) |
| Scanner Room drillables | [DrillableScanFeature.cs](InferiusQoL/Features/ScannerRoom/DrillableScanFeature.cs) |
| Mobile Resource Scanner | [MobileResourceScannerFeature.cs](InferiusQoL/Features/MobileResourceScanner/MobileResourceScannerFeature.cs), [MobileResourceScannerItem.cs](InferiusQoL/Features/MobileResourceScanner/MobileResourceScannerItem.cs) |

## Changelog

Zmeny + bug fixy per verzi: [CHANGELOG.md](CHANGELOG.md).

## Licence

TBD.
