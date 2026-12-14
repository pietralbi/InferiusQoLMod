# Changelog

Vsechny zmeny v Inferius Quality of Life modu.

## Unreleased

- Fixed merged tanks retaining an older saved oxygen supply above their configured capacity (for example, 540 remaining with a 450-capacity MK3). Reconcile on load, equip and settings changes; clamp excess oxygen without refilling partially used tanks. Prefabs now read current settings rather than startup multipliers. Added lifecycle regression checks for both games.
- Rewrote every added item's English/Czech description and registration fallback as native-style equipment text. Removed configuration/default values, hardcoded tank capacity, recipe/unlock instructions and plugin recommendations. Current oxygen/charge stays in the game's secondary tooltip; BZ vehicle descriptions retain the correct vehicle names.

- Balance pass (both games): merged tanks now consume/unlock from two obtainable Ultra High Capacity Tanks, fixing the Below Zero cut-content prerequisite. Fresh defaults: 270/360/450/450 tank oxygen, 1000/2000 Hyper energy, five-item stacks, no free inventory column, 60/s oxygen refill and spare-tank auto-refill off. Existing serialized settings are retained.
- Spread progression: Large Backpack uses Synthetic Fibers instead of Kyanite, MK3 tank uses 2 Nickel instead of Kyanite, and teleport efficiency MK2 uses 2 Nickel instead of Kyanite. BZ Medium Backpack uses Wiring Kit + Diamond instead of Advanced Wiring Kit; BZ reinforced batteries use Diamond instead of Magnetite (one Ruby for the tool battery, two for the cell), MK2 tank uses 2 Ruby instead of Magnetite, and Hyper uses Nickel instead of 2 Magnetite. BZ Jump Jet MK2 consumes native jets + 2 Nickel + Ruby + 2 Titanium; SN keeps its late recipe. Jet defaults: SN 120% hover / 175% thrust consumption; BZ 130% / 150%. See BALANCE.md for recipes, rationale, existing-config guidance and validation.

- Restored the eight original Subnautica Stasis Rifle arm-animation clips into Below Zero's otherwise unchanged player controller, replacing the mismatched Propulsion Cannon workaround. Restored the missing original illumination mask so the rifle body no longer glows solid white. Retains native rifle draw, first-use, charging, firing, reload, bash and holster behaviour. Existing rifles are supported.

- Water filtration (both games): fill both salt and both water output stacks to the configured maximum, including when all four inventory slots are occupied. Resume after taking part of a stack or increasing the stack limit; water respects the consumables stacking option.

- Below Zero: fixed Preston's Delight stacking with the consumables option, including merging after pickup. Feeding adult or baby snow stalkers consumes one fruit from a stack.

- Easy Craft (both games): exclude vehicle storage from interior and range searches, including Prawns docked beneath the base/Cyclops hierarchy and Below Zero Seatruck module inventories (including aquariums). Player inventory and eligible base/Cyclops/drop-pod storage remain available. Verified Subnautica's docking reparenting and added regression coverage for both targets.

- Inventory stacking: first aid kits now stack by default, with a separate "First aid kits stackable" option independent of the consumables setting. Uses the configured maximum stack size in both games.

- Below Zero: enabled the retained native Stasis Rifle with its original Subnautica recipe (computer chip, battery, 2 magnetite, titanium), 2x2 inventory size and five-second Fabricator craft time. Unlocks after learning both the Modification Station and Parallel Processing Unit blueprints, including existing saves; available in Creative. Added a default-on restart-required option, English/Czech text and `qol_status` reporting. Subnautica's rifle is unchanged.

- Verified Aquarium Breeding also covers both tanks in Below Zero's Seatruck Aquarium Module through its existing Aquarium hooks. Each side breeds independently and respects its eight visual slots. Added regression coverage for separate pairs, both tanks breeding and capacity limits.

- Auto-craft now checks blueprint unlocks for every recipe in the ingredient chain in both games. Locked intermediates (such as Below Zero's Parallel Processing Unit or ion battery) no longer make recipes or tooltip ingredients appear craftable, and cannot be auto-crafted. Existing items can still be used without their blueprint.

- Fixed Seatruck recovery scanning detaching installed upgrades: replaced StorageHelper.ScanItems (which constructs InventoryItems and removes previous container bindings) with read-only component inspection. Reuse original inventory wrappers, skip already equipped/duplicate upgrade types before adding, and require an existing empty slot. Recovery also reattaches unassigned solar/other compatible module objects left behind by the earlier scan without creating replacement items. Tests now model native wrapper/container side effects and verify solar preservation, solar recovery, duplicate suppression and occupied-slot protection.

- Fixed a regression in Seatruck slot synchronization during save loading: an equip callback could pre-create later serialized slots, causing vanilla RestoreEquipment to skip their modules. Synchronization now updates only slot indexes and cooldown/charge arrays; native equipment restoration owns slot creation. After loading, reattach any original depth-module objects left unassigned under the upgrade container by the previous bug; never spawn replacements or overwrite occupied slots. Added coverage for solar/depth restoration, repeated loads and orphan recovery without duplication.

- Below Zero Seatruck compatibility: reconcile extended slot indexes and cooldown/charge arrays after initialization, save loading and pilot entry; replace readonly slot-list reads with a shared mutable snapshot so module callbacks and the HUD use the same slots. Recalculate depth protection from equipped hull modules after swaps and loading, and tolerate stale HUD slot indexes. Mobile scanner source checks now reject destroyed Unity player/Seatruck objects before accessing components. Added regression coverage for all twelve module slots, depth-tier changes/removal, cooldown preservation and player teardown.

- Localization: completed English/Czech entries for all custom item names and tooltips, newer submod options, Dynamic Scanner Blips graphics settings, Inventory Viewer, Locker Mover, Teleport Beacon, stack split/restore dialogs and in-game console output. Language files remain authoritative after Nautilus item registration; game-specific tooltip overrides use the same flat key/value format. Added coverage checks for all 27 registered items and both game targets.

- Dynamic Scanner Blips performance: cache pooled blip renderers and localized names per tracker; reuse formatted labels until their resource, rounded distance, language or Show Distance setting changes. Restore labels overwritten by vanilla/other HUD patches, invalidate same-language reloads and release caches on tracker destruction. Camera transforms are read once per styling pass; smooth size and opacity behavior and all original defaults are retained.
- Added renderer-lookup/text-write counters and warmed allocation tests, covering pooled components, threshold crossings, language changes, options and scanner integration in both games.

- Scanner integration: isolated portable-scanner linger, refresh scheduling, discovery order, buffers, warning throttles and vehicle target count per HUD tracker. Tracker destruction releases the state so a second save starts cleanly.
- Scanner handovers refresh once after switching handheld/vehicle/resource, retain accumulated targets throughout linger, and restore vanilla's ten-second cadence when mobile ownership ends. Rendering and ordinary resource/camera callbacks do not add charged scans.
- Scanner performance: share source eligibility checks within each frame, reuse vehicle contexts and target-sort buffers, resolve discovery keys outside sort comparisons, and update vehicle count text only when its value changes. Defaults, scan energy formulas, target accumulation/eviction and dynamic blip appearance are retained.
- Added combined scanner/Dynamic Blips tests for both games, including energy counts, depletion, collection, linger, source handovers, tracker recreation, visibility transpiler arguments and warmed allocation checks. Resource removal no longer deletes unrelated targets with empty IDs.

- Aquarium Breeding: added a runtime interval slider from 5–100 game minutes in steps of 5. New default is 20 game minutes (1200 game seconds / one game day), verified against `CreatureEgg.daysBeforeHatching = 1` and `GetHatchDuration() = 1200 * daysBeforeHatching` in both games (without the fast-hatch cheat; egg prefabs may override the day count). Species staggering scales with the interval; changes reschedule breeding and cancel pending births from the previous interval.

- Ported Aquarium Breeding 1.0.0 for Subnautica and Below Zero: small aquarium fish breed once per same-species pair at a configurable interval with scaled species offsets. Added an enabled-by-default runtime toggle and `qol_status` diagnostics (the original has no options). Standalone Aquarium Breeding takes precedence. Uses the shared LateUpdate hook because BZ has no Aquarium.Update; serial prefab spawning rechecks parents/capacity/lifetime and handles save-loaded tanks without duplicate batches.

- Ported Dynamic Scanner Blips 1.1.2 with its original distance scaling, labels, Graphics options and saved-setting keys. Defaults: 20% minimum size, 100 m threshold, 70% far opacity, distance labels on (original opacity slider reset remains 50%). Enabled by default; standalone plugin takes precedence.

- Below Zero: ported SeatruckThermalAndSolar as Seatruck Solar Charger Module and Seatruck Thermal Reactor Module. Passive modules, native Seatruck Fabricator recipes, creative unlocks, English/Czech names, runtime toggles/rate sliders and `qol_status` diagnostics.
- Balance: retained source recipes (thermal requires Kyanite), solar 200 m falloff, solar 1 energy/s cap and the vanilla Cyclops thermal curve (30–60 C) scaled to 0.5 energy/s for Seatruck standard-cell capacity at default settings and no same-type stacking; standardized crafting to 5 seconds. Charging uses simulation time, handles loaded equipment and stops immediately on module removal or feature disable.
- Migration: retained original SeatruckSolar/SeatruckThermal prefab IDs. Standalone plugins take precedence per module to prevent duplicate registration or charging; remove their DLLs to use Inferius settings.

- Below Zero: added unlimited Table Coral Sample harvesting from Shelf Coral and Coral Bridges. One sample per knife hit; no coral damage, depletion or final state. Configurable and enabled by default.

- Pridan samostatny `BelowZero` build proti nativnim Below Zero assemblies.
- Build-time publicizer nahradil sdileny SN-only `Assembly-CSharp-publicized.dll`.
- Pridana validace game/BepInEx/Nautilus dependencies a bezpecny dual-game deploy.
- Inventory Stacking, Scrollable Inventory, Backpacks, Tank Welder a Mobile Resource Scanner maji nativni Below Zero compile/runtime cesty.
- Mobile Resource Scanner registruje jeden spolecny vehicle modul: Seatruck/Prawn v BZ, Seamoth/Prawn v SN a pouziva BZ Deconstruct bind (default Q) pro handheld menu.
- SN-only Seamoth Turbo a dosud neportovane Prawn Speed/Sonar zustavaji v BZ centralne guardnute.
  Harmony uz jejich patch classy v BZ vubec nezpracovava.
- Scanner Room v BZ zachovava drillable deposits, ale kompilacne i runtime
  vynechava Time Capsules.

## v0.4.1

### Pridano
- **Inventory Viewer** - aggregate prehled vsech polozek napric Inventory + StorageContainery (lockery, carryally vc. drzenych v inventari) v dosahu. Hotkey toggle (default `I`, konfigurovatelny v Options). IMGUI okno s filtrem, refreshem, pocty per TechType + pocty containeru. Iteruje pres `Resources.FindObjectsOfTypeAll<StorageContainer>` aby zachytil i inactive instances.
- **Teleport zdarma v Creative/Freedom modu** - automaticky detekuje pres `GameModeUtils.RequiresPower()`, skip energy check + drain. Take novy toggle `Always free (no energy cost)` v Options pro Survival/Hardcore (default OFF).
- **Scanner Room drillable deposits + Time Capsules** - integrovany DrillableScan jako samostatne konfigurovatelna feature. Skenerova mistnost rozlisuje male sbiratelne suroviny od velkych vrtatelnych lozisek, umi vyhledavat Time Capsules a pouziva vlastni ikony.
- **Mobile Resource Scanner** - integrovany chip podle MobileResourceScanner modu. Po equipnuti umozni vybrat resource pres konfigurovatelny mod input (default leve tlacitko mysi), ale menu i samotny tracking funguji jen kdyz hrac drzi Scanner; pri kazdem refreshi spotrebovava jeho baterii. Options obsahuji range, interval, energy use 0-200%, modifier, require-scanned filtr a volbu zobrazit vsechny TechTypes.

### Opraveno
- **Teleport Beacon byl navic v Mobile Vehicle Bay** - smazan `WithFabricatorType(CraftTree.Type.Constructor)` ktery duplikoval beacon do MVB craft tree. Habitat Builder zahrnuti zustava pres `TechGroup.InteriorPieces`.
- **Cursor unlock pri otevreni Inventory Viewer okna** - prvotne pouzite `Cursor.lockState` nestacilo (Subnautica FPS input modul re-locknul kazdy frame). Fix: `UWE.Utils.lockCursor` flag (stejny pattern jako vanilla PDA / TeleportBeaconUI).
- **DrillableScan Kyanite bug** - puvodni mod pouzival pevny rozsah enum hodnot a preskocil `DrillableKyanite`, ktere ma v aktualni assembly hodnotu 85. Nahradeno explicitni mapou 14 existujicich velkych lozisek. Mercury je cut content a Sulfur nema velke lozisko, proto nejsou v seznamu.

## v0.3.3

### Opraveno
- **Reinforced/Hyper baterie + power celly nesly do nabijecek** - `BatteryCharger.compatibleTech` + `PowerCellCharger.compatibleTech` jsou staticky HashSets s vanilla TechTypes; nase custom typy nebyly v listu. Navic Nautilus `CloneTemplate` neprenasi `EquipmentType` z TechData. Fix: `BatteryItems.InjectIntoChargers()` pridava nase TT do obou HashSetu + explicitni `prefab.SetEquipment(EquipmentType.BatteryCharger / PowerCellCharger)`.
- **Workbench taby se prekryvaji bez radial menu modu** - kdyz hrac nema radial-menu mod (`RadialTabs` / `BetterCraftMenu` / podobne), Modification Station UI prekryva nase custom taby. Fix: detekce radial menu v Plugin.Awake, pri absenci se Workbench taby NEvytvari a upgrady (Backpacks Medium/Large, Hyper baterie, Seamoth Turbo MK2/MK3, Tank Welder, Teleport Efficiency chipy) jdou primo do rootu Workbenche. S radial menu modem se chova standardne s organizovanymi taby.

### Zmeneno
## v0.3.0

### Pridano
- **AutoCraft** (port + integrace EasyCraft modu) - Fabricator/Workbench/Modification Station/Habitat Builder/Mobile Vehicle Bay cerpaji suroviny z okolnich skrini. Rekurzivni auto-craft chybejicich sub-ingredienci (hloubka 5). Vylepsene tooltipy ingredienci s aktualnim pockem.
  - Konfigurovatelny storage mode: **Off** / **Inside base-pod** / **Range** (default Range).
  - Range slider 50-500m (default 100).
  - Return-surplus cil: Inventory nebo Lockers (auto-sorter label supported).
  - **Batch craft** (Shift = x5, Ctrl = x10, konfigurovatelne) - integrovano do AutoCraft flow. Pokud chybi suroviny pro plny batch, scale-down na max affordable.
  - **Craft speed** slider 50-500% (default 100% = vanilla). Zrychleni = vyssi energy cost v pomeru.
- **Oxygen Auto-Refill** - rychlejsi doplneni kysliku pri vynoru na hladinu nebo v moonpoolu/habitatu. Konfigurovatelna rychlost (default 120/sec, vanilla 30/sec). Option doplnuje i **vsechny volne lahve v inventari**, ne jen equipnutou.
- **Locker Mover** - (pridan v 0.2.0, v 0.3.0 zustava) - presun plne skrine pres keybind G do in-memory clipboardu, pak na prazdnou skrin stejneho typu.
- Detekce `EasyCraft` modu - pokud puvodni EasyCraft instalovan, WARNING at ho uzivatel odinstaluje (patche se biji, nas AutoCraft je plnohodnotna nahrada).

### Opraveno
- **Harmony PatchAll robustness** - patche se ted aplikuji per-class s try/catch. Drive selhani jednoho patche (napr. OxygenManager.Awake ktery neexistuje) shodilo vsechny nasledujici patche. Ted jeden bad patch nenabourava ostatni, viditelne v logu jako `Harmony patches applied (ok=X, failed=Y)`.
- **Config slider reset bug** - pri zmene jednoho slideru (napr. AutoCraft range) se inventar resetoval na vanilla velikost. Pricina: Nautilus pri save pouziva fresh instance configu s defaulty pro nezmenene pole; my jsme pak `ApplyRuntime(__instance)` propsali defaults misto user values. Ted singleton se reloaduje z JSON pred ApplyRuntime.

### Zmeneno
- Stary jednoduchy `BatchCraft` (Shift x5 / Ctrl x10) smazan - nahrazen AutoCraft portem s plnou funkcionalitou (nearby storage + recursive auto-craft + batch + speed).

---

## v0.2.0

### Pridano
- **Locker Mover** - presun plneho Lockeru / Wall Lockeru / Waterproof Lockeru / Carryallu. Zamer na plnou skrin + klavesa (default G) -> obsah do clipboardu. Opakovany stisk na prazdnou skrin stejneho typu -> obsah zpet.

### Technicky detail
- Clipboard pouziva skryty `ItemsContainer` 16x16 misto plain GO - Pickupable se korektne deaktivuji pres vanilla AddItem/RemoveItem path (zadne duplicity na zemi).
- Init pres Harmony postfix na Player.Awake (GO vytvoreny v Plugin.Awake koncil v DontDestroyOnLoad limbu bez Update ticku).
- Lokalizace EN + CZ.

---

## v0.1.x (pre-release iterace)

### Pridano postupne
- **Inventory Resize** - konfigurovatelne extra radky/sloupce pro hracuv inventar. Runtime update slideru.
- **Locker Resize** - vetsi vanilla Locker, Wall Locker, Waterproof Locker, Carryall, vehicle storage. Default 6x8 / 4x5.
- **Batohy** (3 tiery Small/Medium/Large) - osazuji se do Chip slotu, pridavaji extra radky inventare. Progressive recept. SlotExtender detekce pro extra Chip sloty.
- **Seamoth Turbo** (3 tiery + efficiency handling) - vehicle modul, sprint + modul = boost rychlosti. Surface falloff, Power Upgrade Module discount.
- **Merged Tanks** (4 tiery) - spojene kyslikove lahve z 2x Plasteel. T4 lightweight bez speed penalty.
- **Battery Rework** - Reinforced / Hyper tiery baterii a power cellu.
- **Teleport Beacon** - buildable teleport zarizeni s UI menu (pojmenovani, vyber cile, vzdalenost, cena). 3 efficiency chipy. Model klonovany z Power Transmitteru.

### Detekce modu
- `RamunesCustomizedStorage`, `AdvancedInventory`, `BagEquipment`, `SlotExtender` - feature gating pri konfliktu.

### Lokalizace
- Kompletni EN + CZ preklady (item names, tooltipy, Options menu labely).
