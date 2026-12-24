# Inferius Quality of Life

A modular Quality-of-Life package for Subnautica. One mod, many improvements - all configurable, all can be toggled individually.

---

## English description (for Nexus Mods Description tab)

### What it does

**Inferius Quality of Life** bundles the most-requested QoL tweaks into a single mod. Every feature is optional and configurable in-game (Options → Mods → Inferius Quality of Life). All item names, tooltips and labels are localized (English + Czech).

### Features

**Aquarium Breeding (Subnautica + Below Zero)**
- Small aquariums breed one offspring per same-species pair at a configurable interval, staggered by species, while space is available.
- Default: 20 game minutes (one game day), matching the base Alien Containment egg hatch duration verified in both games. Individual egg prefabs may override their hatch duration.
- Ported from Aquarium Breeding 1.0.0, which has no options. Inferius adds an enabled-by-default toggle and a breeding interval slider (5–100 game minutes, steps of 5); both apply without a reload.
- If the original standalone plugin is installed, it takes precedence to prevent duplicate breeding. Alien Containment breeding is unchanged.

**Inventory**
- **Enlarge player inventory** - add configurable rows/columns. Runtime updates when you move the slider.
- **Bigger lockers** - resize vanilla Locker and Wall Locker to custom dimensions (default 6×8 / 4×5). Works both on newly-built and existing lockers.
- **Visible locker interiors** - full vanilla Lockers show safe renderer-only visual copies of stored items. Stacks intentionally show as one item.

**Backpacks** (3 tiers)
- Equip in Chip slot for extra inventory rows. Progressive recipe chain: Small → Medium → Large. Each tier consumes the previous + new materials.

**Seamoth Turbo** (3 tiers + efficiency handling)
- Vehicle module. Hold Sprint while piloting + module installed = speed boost with higher drain.
- Surface falloff: boost smoothly fades as you approach the surface (no more "jumping out of water" glitches).
- Respects vanilla Vehicle Power Upgrade Module discount.
- Each tier has its own speed/drain multiplier in config.

**Merged Oxygen Tanks** (4 tiers)
- Craft in Modification Station. T1 combines 2× Ultra High Capacity Tank; T2/T3/T4 upgrade the previous merged tank.
- T1/T2/T3: inherit vanilla Plasteel speed penalty (weight).
- **T4 Lightweight**: same capacity as T3 but no speed penalty.

**Battery Rework**
- **Reinforced Battery / Power Cell** (default 250/500) - mid-game tier, crafted in the Modification Station.
- **Hyper Battery / Power Cell** (default 1000/2000) - endgame tier in Modification Station, consumes Ion Battery/Cell in recipe.

**Teleport Beacon**
- Late-game interior piece in Habitat Builder, unlocked from the Nuclear Reactor blueprint. Uses a Power Transmitter-style beacon model.
- Click the beacon to open a menu: rename it, see all other beacons with distance + energy cost, teleport to any of them.
- Energy cost is distance-based (base cost + per-100m factor). Recipe uses late-game power/precursor materials.
- **3 Efficiency Chips** (MK1/MK2/MK3) - craft them and install directly in the beacon UI. Each tier reduces teleport cost (default 75% / 50% / 25% of base).
- Teleport drops you exactly 2m in front of the target beacon, facing it - consistent landing.

**Locker Mover** *(since v0.2.0)*
- Relocate full lockers without manually unloading every item. Point at a full Locker / Wall Locker / Waterproof Locker / Carryall, press the keybind (default `G`) - the contents move to an in-memory clipboard and the locker becomes empty (ready to deconstruct).
- Point at a new empty locker of the same type and press the key again - contents drop back in.
- Single-slot clipboard. Current limitation: contents are lost on save/quit while the clipboard is non-empty (v1 does not persist).

**AutoCraft** *(since v0.3.0, port of EasyCraft by Wintik)*
- Fabricator/Workbench/Modification Station/Habitat Builder/Mobile Vehicle Bay pull ingredients from **nearby storage** (default: Range 100m, configurable 50-500m; or Inside base/pod, or Off).
- **Recursive auto-craft** of missing sub-ingredients (depth 5). If you have Titanium + Lithium but miss Plasteel, it crafts the Plasteel for you.
- **Batch craft** - hold **Shift** (default x5) or **Ctrl** (default x10) while clicking a recipe. Multipliers configurable. If you don't have enough for the full batch, scales down to the maximum you can afford.
- **Craft speed** slider (50-500%, default 100% = vanilla). Faster crafting drains proportionally more energy.
- **Better ingredient tooltips** - shows current count vs required.
- **Return surplus** - leftover crafted items go to Inventory or nearest Autosorter locker (configurable).

**Oxygen Auto-Refill** *(since v0.3.0)*
- Faster oxygen tank refill when you surface above water or enter a moonpool/habitat. Vanilla rate is 30 units/sec; default here is 60/sec (configurable up to 300).
- Toggle: refill **all oxygen tanks in your inventory**, not just the equipped one.
- No free oxygen underwater - refill only triggers where vanilla already breathes you (surface + pressurised interiors).

**Inventory Viewer** *(since v0.4.1)*
- Hotkey-toggleable overlay (default `I`) showing **all items aggregated** across your Inventory + nearby StorageContainers (lockers, carryalls including ones held in inventory).
- Search filter, item counts per TechType, container counts.
- Range configurable (0 = no limit).

**Mobile Resource Scanner**
- Craft and equip a Chip that lets the HUD resource tracker scan around your current position while you hold a powered Scanner.
- Draw the Scanner and open the resource menu with the configured input (default **Q**), then choose the resource to track.
- Vehicle scanning supports Seamoth/Prawn in Subnautica and one shared module for Seatruck/Prawn in Below Zero.
- Active tracking drains the held Scanner battery on each refresh; energy use is configurable from 0-200%.
- Range, scan interval, energy use, modifier, scanned-only filter and full-TechType listing are configurable.

### Compatibility

The mod detects and respects these other mods:
- **AdvancedInventory** - our (planned) scrollable inventory stays off
- **SlotExtender** - detected, extra Chip slots help with multi-chip setups

### Configuration

- **Options menu** (Options → Mods) - each feature has its own section with toggles and sliders. Changes are saved to `BepInEx/config/InferiusQoL/config.json` and applied at runtime where possible.
- **Console commands** (`~` key): `qol_status` for overview, `qol_log_level` to change verbosity, and more.

### Requirements

- Subnautica or Subnautica: Below Zero
- BepInEx 5.x
- Nautilus (the modern replacement for SMLHelper)

### Below Zero compatibility

**Seatruck Solar Charger Module / Seatruck Thermal Reactor Module**: passive
power-cell charging: solar up to 1 energy/s and thermal up to 0.5 energy/s by
default. Solar fades to zero at 200 m; thermal uses the Cyclops curve from 30 to 60 C. Same-type modules do not
stack. Craft in Fabricator > Upgrades > Seatruck Upgrades after unlocking the
Seatruck; thermal requires Kyanite. Separate runtime toggles and 0–200% rate
sliders. Disable the standalone Seatruck_Solar/Seatruck_Thermal DLLs to migrate;
existing items keep their IDs. Installed standalone plugins take precedence.

The Below Zero build uses BZ's own assemblies and automatically skips SN-only
Time Capsule behavior. Inventory Stacking, Scrollable Inventory, Backpacks,
Tank Welder, and Mobile Resource Scanner have native BZ paths. The scanner has
one shared module for the Seatruck and Prawn Suit (Seamoth and Prawn Suit in SN) and reuses BZ's Deconstruct binding (default
Q) while the held Scanner is active. The Sonar module highlights nearby
terrain and fits the same vehicles. Craft both modules under Vehicle Upgrade
Console > Common Modules in either game. BZ also offers them under Fabricator >
Upgrades > Common Modules. Seamoth Turbo and Prawn Speed remain guarded in BZ. `qol_status` reports the
effective state.

### Credits

Built on top of BepInEx, Nautilus and Harmony. Localization contributors welcome - drop a new JSON file in `LanguageFiles/`.

---

## Český popis (pro Nexus Mods Description)

### Co mod dělá

**Inferius Quality of Life** je modulární Quality-of-Life balíček pro Subnauticu v jednom modu. Každá featura je volitelná a konfigurovatelná přímo ve hře (Options → Mods → Inferius Quality of Life). Všechny názvy položek, tooltipy a popisky jsou v angličtině i češtině.

### Featury

**Inventář**
- **Zvětšený inventář hráče** - přidání konfigurovatelných řádků/sloupců. Změna sliderů v Options se projeví ihned.
- **Větší skříně** - mění vanilla Locker a Wall Locker na vlastní rozměry (default 6×8 / 4×5). Funguje na nově postavené i existující skříně.

**Batohy** (3 tiery)
- Osazují se do Chip slotu, každý tier přidá extra řádky. Progresivní recept: Malý → Střední → Velký. Vyšší tier spotřebuje nižší + další materiály.

**Seamoth Turbo** (3 tiery + detekce efektivity)
- Vehicle modul. Sprint + modul při pilotáži = boost rychlosti s vyšší spotřebou.
- Surface falloff: boost plynule klesá jak se blížíš k hladině (žádné skoky nad vodu).
- Respektuje vanilla Vehicle Power Upgrade Module slevu na spotřebě.
- Každý tier má vlastní multiplikátor rychlosti a spotřeby v Options.

**Spojené kyslíkové lahve** (4 tiery)
- Craft ve Vylepšovací stanici. T1 spojí 2× Ultra High Capacity Tank; T2/T3/T4 vylepšují předchozí spojenou lahev.
- T1/T2/T3: dědí vanilla Plasteel penalty na rychlost plavání (váha).
- **T4 Odlehčená**: stejná kapacita jako T3 bez jakéhokoliv penalty.

**Rework baterií**
- **Reinforced Baterie / Power Cell** (default 250/500) - mid-game tier, craft ve Vylepsovaci stanici.
- **Hyper Baterie / Power Cell** (default 1000/2000) - endgame tier ve Vylepšovací stanici, recept spotřebuje Ion Baterii/Cell.

**Teleportační maják**
- Buildable interior piece v Habitat Builderu. Model mini-Aurory (mesh z Starship Souvenir).
- Klikni na maják → menu: pojmenuj ho, ukáže všechny ostatní majáky s vzdáleností a cenou, teleport na libovolný.
- Energetická cena je úměrná vzdálenosti (základ + per-100m faktor).
- **3 Efficiency čipy** (MK1/MK2/MK3) - vyrob je, osaď v UI majáku. Každý tier snižuje cenu (default 75% / 50% / 25% z plné).
- Teleport tě přesně na 2 m před cílový maják, čelem k němu - konzistentní místo dopadu.

**Stěhování skříní (Locker Mover)** *(od v0.2.0)*
- Přesuň plnou skříň bez ručního vyndávání každé položky. Zaměř plný Locker / Wall Locker / Waterproof Locker / Carryall a stiskni klávesu (default `G`) - obsah se přesune do in-memory clipboardu, skříň zůstane prázdná (připravená k demontáži).
- Zaměř novou prázdnou skříň stejného typu a stiskni klávesu znovu - obsah se přesype zpět.
- Single-slot clipboard. Aktuální omezení: obsah clipboardu nepřežije save/quit (v1 neperzistuje).

**AutoCraft** *(od v0.3.0, port mod EasyCraft od Wintik)*
- Fabricator/Workbench/Modification Station/Habitat Builder/Mobile Vehicle Bay čerpají suroviny z **okolních skříní** (default: Range 100m, konfigurovatelné 50-500m; nebo Inside base/pod, nebo Off).
- **Rekurzivní auto-craft** chybějících sub-ingrediencí (hloubka 5). Když máš Titanium + Lithium ale chybí Plasteel, mod ti Plasteel sám vytvoří.
- **Batch craft** - drž **Shift** (default x5) nebo **Ctrl** (default x10) při kliknutí na recept. Násobiče konfigurovatelné. Pokud nemáš dost na plný batch, scale-down na maximum které si můžeš dovolit.
- **Craft speed** slider (50-500%, default 100% = vanilla). Zrychlení = poměrně vyšší spotřeba energie.
- **Lepší tooltipy** s aktuálním počtem surovin vs. potřeba.
- **Return surplus** - přebytky z auto-craftu jdou do Inventáře nebo nejbližší Autosorter skříně (konfigurovatelné).

**Auto-doplnění kyslíku** *(od v0.3.0)*
- Rychlejší doplnění O2 tanku po vynoru nad hladinu nebo v moonpoolu/habitatu. Vanilla = 30 units/sec, default zde 60/sec (konfigurovatelné až 300).
- Toggle: doplnit **všechny lahve v inventáři**, ne jen equipnutou.
- Žádný kyslík zdarma pod vodou - refill se spouští jen tam, kde tě vanilla i tak dýchá (hladina + pressurizované interiéry).

**Přehled inventáře (Inventory Viewer)** *(od v0.4.1)*
- Hotkey toggleable overlay (default `I`) - **agregovaný seznam všech položek** napříč Inventářem + okolními StorageContainery (lockery, carryally včetně držených v inventáři).
- Search filter, počty per TechType, počty kontejnerů.
- Konfigurovatelný dosah (0 = bez limitu).

**Mobile Resource Scanner**
- Vyrob a osaď Chip, který dovolí HUD resource trackeru skenovat okolo aktuální pozice hráče, pokud držíš nabitý Scanner.
- Vezmi Scanner do ruky a menu otevři přes nastavený input (default **Q**), potom vybereš sledovanou surovinu.
- Vehicle scanning podporuje Seamoth/Prawn v Subnautice a jeden společný modul pro Seatruck/Prawn v Below Zero.
- Aktivní tracking spotřebovává baterii drženého Scanneru při každém refreshi; spotřeba je konfigurovatelná od 0 do 200%.
- Dosah, interval skenu, spotřeba, modifier, filtr jen naskenovaných položek a zobrazení všech TechTypes jsou konfigurovatelné.

### Kompatibilita

Mod detekuje a respektuje tyto další mody:
- **RamunesCustomizedStorage** - naše locker resize se nezapne, pokud ho máš
- **AdvancedInventory** - naše (plánovaná) scrollable inventář se nezapne
- **BagEquipment** - naše batohy se nezapnou
- **SlotExtender** - detekován, extra Chip sloty pomáhají s multi-chip setupem

### Konfigurace

- **Options menu** (Options → Mods) - každá featura má vlastní sekci s toggly a slidery. Změny se uloží do `BepInEx/config/InferiusQoL/config.json` a aplikují runtime kde je to možné.
- **Konzolové příkazy** (`~` klávesa): `qol_status` pro přehled, `qol_log_level` pro změnu verbosity, další.

### Požadavky

- Subnautica nebo Subnautica: Below Zero
- BepInEx 5.x
- Nautilus (moderní náhrada SMLHelperu)

### Kompatibilita Below Zero

**Solární nabíjecí modul Seatrucku / Termální reaktorový modul Seatrucku**:
pasivní nabíjení, výchozí maximum 1 energie/s pro solární a 0,5 energie/s pro termální modul. Solární výkon klesá
na nulu ve 200 m, termální používá křivku Cyclopsu od 30 do 60 °C. Stejné typy se
nesčítají. Fabricator > Upgrades > Seatruck Upgrades; termální recept vyžaduje
Kyanite. Samostatné přepínače a výkon 0–200 %. Při přechodu vypněte původní
Seatruck_Solar/Seatruck_Thermal DLL; ID existujících předmětů zůstávají zachována.
Pokud jsou původní pluginy nainstalované, mají přednost.

Below Zero build používá vlastní BZ assemblies a automaticky vynechá SN-only
Time Capsule chování. Inventory Stacking, Scrollable Inventory, batohy, Tank
Welder a Mobile Resource Scanner mají nativní BZ cesty. Scanner má jeden společný
modul pro Seatruck a Prawn Suit (v SN pro Seamoth a Prawn Suit) a při drženém Scanneru používá BZ Deconstruct bind
(default Q). Modul sonaru zvýrazňuje okolní terén a pasuje do stejných
vozidel. V obou hrách se vyrábějí v nabídce společných modulů v konzoli pro
vylepšování vozidel. V BZ jsou také ve Fabricatoru pod Upgrades.
Guardnuté zůstávají Seamoth Turbo a Prawn Speed.
`qol_status` ukazuje efektivní stav featur.

### Poděkování

Postaveno na BepInEx, Nautilus a Harmony. Překlady do dalších jazyků vítány - stačí JSON soubor do `LanguageFiles/`.
