# Dual Seasons: Real-World Climate & Holidays

A lightweight, modular **RimWorld 1.7** mod (Waylith engine / CoreCLR / .NET 10) that blends your real-world calendar and seasons into the game with minimal TPS impact.

- **Hard dependency:** Harmony (`brrainz.harmony`) only
- **Optional soft support:** Anomaly (`Ludeon.RimWorld.Anomaly`) and Vanilla Factions Expanded - Medieval / Medieval 2 (`VFEM_Wine` / `VFEM2_Wine`)
- **Languages:** English and Spanish (keyed strings + `DefInjected` translations)

## Key Features

### 1. Combined Real-World + In-Game Seasons
- Patches `GenTemperature.GetTemperatureFromSeasonAtTile` to add a real-world seasonal curve on top of the map's in-game season—producing **Double Winter**, **Double Summer**, or **Neutralized** seasons (or neutral transitions).
- **Calculation modes:**
  - *Proportional to biome* (default): Scales by the tile's `GenTemperature.SeasonalShiftAmplitudeAt(tile)`, keeping tropical tiles gentle.
  - *Fixed °C offset*: Configurable peak offset between 5°C and 25°C (default: 15°C).
- Configurable intensity multiplier (`0.00`–`2.00`), Northern/Southern real-world hemisphere toggle, optional thermal lag (+28 days from the June 21 solstice peak to July 19), and manual month override (`1`–`12`).

### 2. 10 Synchronized Real-World Holidays
Triggers when both the real-world date and the in-game quadrum day match—either **Strict** (exact day) or **Flexible** (±1–3 real days and ±1–3 in-game days, including year-boundary wrap).

| Holiday | Real-World Date | In-Game Date | Default | Behavior |
| --- | --- | --- | --- | --- |
| **New Year** | Jan 1 (fixed) | 6 Decembary | On | Drops 1 festive drink per colonist (`VFEM2_Wine` / `VFEM_Wine` if loaded, else Beer) + 1-day Festive Spirit mood |
| **Valentine's Day** | Feb 14 (fixed) | 13 Decembary | On | Chocolate delivery per colonist (extra for lovers/spouses) + Festive Spirit mood |
| **St. Patrick's Day** | Mar 17 (fixed) | 3 Aprimay | On | Friendly green-clad brewer arrives with Beer (and Wine if VFE Medieval/2 is loaded); falls back to a Beer drop pod if no friendly faction exists |
| **Easter** | `EasterDates` XML (2027–2036) + Computus fallback | 5 Aprimay | On | Chocolate drop pod per colonist + optional wild hares |
| **April Fools** | Apr 1 (fixed) | 6 Aprimay | On | Harmless red threat alarm (0 enemies), followed hours later by a resolution letter |
| **Summer Solstice** | Jun 21 (fixed) | 4 Jugust | On | 1-day Festive Spirit colony-wide mood condition |
| **Halloween** | Oct 31 (fixed) | 11 Septober | On | Optional eerie fog; with Anomaly active, threat-scaled Shambler assault (capped & optionally deferred during active threats); without Anomaly, configurable Treat/Trick fallback |
| **Thanksgiving** | 4th Thursday of Nov | 15 Septober | On | Wild turkey flock scaled by colonists (capped), optionally mild manhunter ("Revenge of the Turkeys") |
| **Christmas** | Dec 25 (fixed) | 5 Decembary | On | Useful gifts budgeted at 1% of colony wealth (configurable min/max per colonist & total cap), optional coal for Pyromaniac/Bloodlust colonists, + Festive Spirit mood |
| **Chinese New Year** | `ChineseNewYearDates` XML (2027–2036) | 12 Decembary | **Off** | Silver "red envelope" scaled by colonists and wealth + Festive Spirit mood |

- Movable dates are defined in `Defs/HolidayDefs/MovableHolidayDates.xml` (`EasterDates` and `ChineseNewYearDates` for 2027–2036; Easter also includes a built-in Anonymous Gregorian Computus fallback).
- Festive Spirit (`DualSeasons_FestiveMood`) applies a +12 mood thought (`DualSeasons_FestiveMood_Flat`, or `DualSeasons_FestiveMood_Psychic` scaled by `PsychicSensitivity` if enabled in settings).
- Each holiday can be individually toggled in Mod Settings, alongside built-in testing tools: simulated ISO date override, celebrated-key reset, and per-holiday **Test** buttons.

### 3. 60-Day Calendar & Upcoming List UI
- Compact bottom-bar **Dual Seasons** button (can be toggled in Mod Settings) opens an interactive `MainTabWindow_Calendar` featuring:
  - Header showing the real-world date (with simulated/manual-month tags), in-game date, real vs. game season comparison, combined status badge, and live °C offset for the current tile.
  - **Calendar (60-Day Grid)** tab: 4×15 quadrum layout (`Aprimay`, `Jugust`, `Septober`, `Decembary`) with current-day highlight, holiday icons, status tinting, and tooltips.
  - **Upcoming List** tab: Scrollable list ordered by in-game days until each holiday with icon, name, game day, real date, and status.
  - **Detail footer:** Displays the selected holiday's game/real dates, status, and summary.

### 4. Performance & Save Safety
- `Patch_GenTemperature_GetTemperatureFromSeasonAtTile` reads only cached values (no `DateTime` calls or allocations per query).
- Real-world local date is refreshed only on session start/load, when entering an active holiday's in-game day, and every 3 in-game days (180,000 ticks); day checks run every 250 ticks and deferred-holiday retries every 2,500 ticks.
- Persists only compact data per save: `celebratedKeys`, `aprilFoolsResolveTick`, and `deferredHolidayDefNames`.
- Safe to add to existing saves; requires only Harmony.

## Requirements
- RimWorld **1.7**
- [Harmony](https://github.com/pardeike/HarmonyRimWorld/releases/latest) (`brrainz.harmony`)

## Installation
1. Download or clone this repository into your RimWorld `Mods/` folder as `DualSeasons/` (so `About/About.xml` is at `Mods/DualSeasons/About/About.xml`).
   - A precompiled Release assembly is included at `Assemblies/DualSeasons.dll`.
2. Ensure **Harmony** is installed and enabled **above** Dual Seasons in your mod list.
3. Optional: Load `Ludeon.RimWorld.Anomaly` and/or `OskarPotocki.VFE.Medieval2` above Dual Seasons (also configured in `loadAfter`).

## Building from Source
The project (`Source/DualSeasons.csproj`) targets `net10.0` (RimWorld 1.7 Waylith / CoreCLR) and auto-detects common Steam install paths for RimWorld and Harmony.

```powershell
dotnet build Source/DualSeasons.csproj -c Release
```

If RimWorld or Harmony is installed in a custom location, pass the paths explicitly:

```powershell
dotnet build Source/DualSeasons.csproj -c Release -p:RimWorldDir="C:\path\to\RimWorld" -p:HarmonyModDir="C:\path\to\Harmony"
```

The compiled DLL is written directly to `Assemblies/DualSeasons.dll` (`TreatWarningsAsErrors` enabled, no PDB generated).

## License
Released under the [MIT License](LICENSE). Copyright (c) 2027 2Hard2Carry.
