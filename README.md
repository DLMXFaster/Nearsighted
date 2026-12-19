# Nearsighted Mod
<div align="center">
<a href="https://www.nexusmods.com/scavprototype/mods/1169">
<img alt="Nearsighted" width="1280" height="640" src="https://github.com/user-attachments/assets/ce9bb62e-4ece-401f-85d4-ef8a4eabde17" />
</a>
</div>

<div align="center">

[![Latest Release](https://img.shields.io/github/v/release/DLMXFaster/Nearsighted?style=flat-square&include_prereleases&logo=github&label=Version)](https://github.com/DLMXFaster/Nearsighted/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/DLMXFaster/Nearsighted/total?style=flat-square&color=blue&logo=github&label=Downloads)](https://github.com/DLMXFaster/Nearsighted/releases)
[![NexusMods](https://img.shields.io/badge/NexusMods-1169-orange?style=flat-square)](https://www.nexusmods.com/scavprototype/mods/1169)
[![Game Version](https://img.shields.io/badge/Game_Version-v1.1-darkgreen?style=flat-square&logo=steam)](https://store.steampowered.com/app/4576490)

[![BepInEx](https://img.shields.io/badge/BepInEx-5.4.x-yellow?style=flat-square)](https://github.com/BepInEx/BepInEx/releases)
[![CUCoreLib](https://img.shields.io/badge/CUCoreLib-1.2%2B-blueviolet?style=flat-square)](https://www.nexusmods.com/scavprototype/search?gsearch=CUCoreLib)
</div>

Email address:
QQ: 2494186968@qq.com
Outlook: bilibili_dlmx@outlook.com
<img width="128" height="128" alt="2fbbd3a58a166c653fe2590ffb83d922" src="https://github.com/user-attachments/assets/c9628656-bc4b-4ac8-8710-157931c8b105" />

---

## Introduction
> Already compatible with CasualtiesMP (Casualties-Together).

Nearsighted adds two physiological systems to *Casualties: Unknown*: **myopia** and **night vision**. What you do in the game now changes how you see it. Spend too long focusing on things at arm's length and your eyesight slowly degrades; spend enough time in the dark and your eyes adapt.

Craft corrective eyewear from scavenged materials to fight the blur, and rely on night vision to navigate places where no lamp reaches. New optical materials and wearable glasses are fully integrated with the vanilla crafting system and persist with your save.

---

## Key Features

### Myopia System

- Extended close-range focus steadily increases myopia severity. Visual clarity and maximum viewing distance shrink as it rises.
- At higher severity, myopia applies penalties: reduced happiness, head pain, and at extreme levels episodes of **daze** in which the character collapses and consciousness swings for 5-30 seconds.
- Stage feedback through vanilla moodles: mild / moderate / severe nearsightedness, then mild / moderate / severe blindness.

### Night Vision System

- Remaining in darkness for a while slowly raises night vision, improving visibility in low light.
- Returning to a lit area, or carrying your own light source, makes night vision fade quickly.
- Capped at 2.0. Severe myopia (above 1.0) lowers the maximum night vision capacity you can reach.

### Real Light-Level Detection

- The mod does not check "did the aim ray hit a lamp". It evaluates the actual light intensity reaching the player, using URP 2D light falloff.
- Point lights, cone flashlights, parametric and sprite-shaped lights are all covered. The game's ambient light (0 / 0.12 / 0.4 / 0.7) is handled separately, so a dim 0.12 ambient environment still counts as darkness and night vision can still build up.
- Glowing eyes (FacialExpression lights) and lights attached to the player are excluded.
- The recurring "isInLight" debug log was removed; use the `nearsighted lights` console command when you want to inspect nearby light sources.

### Craftable Equipment

- Two tiers of corrective glasses, worn in the head/eye slot, reduce effective myopia by 0.5 and 1.0 points.
- While glasses are worn, conflicting items cannot be equipped in the same slot.

### Fragile Eyewear and Glass Tools

- Falls of **10 blocks** or more start damaging glasses and lenses; at **20 blocks** they shatter completely. Damage starts at **1%** and rises along a quadratic curve up to 100% (instead of a flat 50% drop at the threshold).
- Fragility multiplier: basic glasses x1.25, advanced glasses x0.75, thin lens x1.3, thick lens x0.85, glass sword x0.25, glass pickaxe x0.25.
- Worn, held, or carried in a backpack - all count. Climbing down a ladder does not. Dropped items take fall damage on impact.
- Tools wear out: the Glass Sword lasts **15 hits**, the Glass Pickaxe lasts **150 hits**. When a glass tool's condition reaches 0 it breaks and drops **1-4 Glass Shards**.

### Glass Sword and Glass Pickaxe

- Glass Sword: one-hit combat damage, 15 uses, value 20.
- Glass Pickaxe: 100 attack damage, 1000 structural (mining) damage, 150 uses, value 20.
- Both are fragile and can be broken by falls just like glasses.

### In-Game Settings Panel

- Press **F1** (configurable, see `[UI] ToggleKey`) to open a settings panel styled after the game's own UI.
- Every setting is available: toggles for boolean options, sliders with **numeric input fields** (values are clamped to each slider's range) for numeric options, and a **Reset to defaults** button.
- Changes apply immediately and are saved to the config file. Language switching updates the panel labels live.
- The keybind itself can be changed from the panel: click the key button, then press the new key (Esc cancels).
- While the panel is open the character cannot move, attack, or use items, and myopia does not increase.

### Multiplayer (Casualties: Together)

- Compatible with singleplayer and with Casualties: Together through CUCoreLib's `MultiplayerApi`.
- The local player body is resolved via `MultiplayerApi`; other players' glasses never affect your myopia bonus.
- Host config wins when a session starts; settings are synced by a CUCoreLib sync module.
- Glass shards spawned from blocks, broken tools and broken eyewear are host-authoritative and network-registered so all players see them; world-item fall damage is applied by the host only.
- Myopia and night vision are `BodyStatus` values synced per player by CUCoreLib.

### Localization

- Follows the game language: item names and descriptions, moodles, config descriptions, console output and log messages are all localized.
- Language files live next to the plugin: `Nearsighted <language>.json` - currently `Nearsighted zh-CN.json`, `Nearsighted EN.json` and `Nearsighted RU.json`.
- If the file for the current language is missing, the mod falls back to Chinese; if no file exists at all, built-in Chinese text is used.
- Switching languages does not require a restart. Everything updates within about a second, including item names in the UI.
- Language file lookup is case-insensitive, so `RU` and `ru` both work on case-sensitive file systems.

### Save Persistence

- Myopia severity and night vision progress are stored in your save under `NearsightedMod_prescription` and `NearsightedMod_nightvision` and continue across sessions. If the mod is removed, that stored data is simply no longer read.

### Update Check

- On startup the mod checks GitHub Releases (`DLMXFaster/Nearsighted`) for a newer version and prints a short notice in the **in-game console** and the log, for example `[Nearsighted] Update available: 1.1.0 (current 1.0.0)`.
- Controlled by `[Update] CheckForUpdates`. No API key is required.

### API for Mod Authors

- Version 1.0 exposes `Nearsighted.NearsightedApi`: read and set myopia/night vision for any `Body`, get the effective (glasses-corrected) myopia, listen for stage/night vision/UI events, open or close the settings panel, register custom fragile items, spawn glass shards and reset the config.
- Item ids are exposed as constants (`ThinLensId`, `ThickLensId`, `MyopiaGlassesId`, `AdvancedMyopiaGlassesId`, `GlassSwordId`, `GlassPickaxeId`, `GlassShardId`).
- Full reference: `Nearsighted API.md`.

### Highly Configurable

- Toggle the myopia and night vision systems independently.
- Adjust accumulation time, gain multipliers, close-range detection range, and the light threshold.
- Blur strength, blur start, blackout start, beam width, clear radius and night vision strength are configurable.
- Multiplayer behaviour, fall damage thresholds and the UI keybind are configurable too.
- Every numeric option has a minimum and maximum enforced by the in-game panel.

### Console Commands

- Type `nearsighted` commands in the in-game console to inspect or override values, force a daze, or dump nearby light sources.
- When the mod loads, the console prints `[Nearsighted] v1.0.0 loaded.` so you can confirm it is active.

---

## New Items

| Item | ID | Type | Weight | Value | Effect |
|---|---|---|---|---|---|
| Thin Lens <img width="16" height="16" alt="thin_lens" src="https://github.com/user-attachments/assets/f0ad494e-6340-43df-9063-38f9209e096d" /> | `thin_lens` | Material | 0.1 | 20 | Precision-ground glass lens, core component of basic optics |
| Thick Lens <img width="16" height="16" alt="thick_lens" src="https://github.com/user-attachments/assets/80063e8b-c5ad-4c6f-9932-9a8177f2d9ee" /> | `thick_lens` | Material | 0.1 | 20 | Thicker lens with better optical properties, used for advanced eyewear |
| Basic Myopia Glasses <img width="16" height="16" alt="glasses" src="https://github.com/user-attachments/assets/0e78561d-0ad2-48f9-9278-67e615e21847" /> | `myopia_glasses` | Equipment (head/eyes) | 0.5 | 50 | Reduces effective myopia by 0.5 |
| Advanced Myopia Glasses <img width="16" height="16" alt="advanced_glasses" src="https://github.com/user-attachments/assets/43c0e203-ad65-423a-88a5-a1414a3c7482" /> | `advanced_myopia_glasses` | Equipment (head/eyes) | 0.5 | 150 | Reduces effective myopia by 1.0, very tolerant of falls |
| Glass Sword <img width="64" height="64" alt="glass_sword" src="https://github.com/user-attachments/assets/38baaa3b-2cee-444b-9b49-a43a38d48698" /> | `glass_sword` | Tool | 1.5 | 20 | Extreme damage, 15 uses, fragile |
| Glass Pickaxe <img width="64" height="64" alt="glass_pickaxe" src="https://github.com/user-attachments/assets/92ddeefd-b0cb-4145-8d2a-1532b660b6eb" /> | `glass_pickaxe` | Tool | 2.0 | 20 | Extreme mining damage, 150 uses, fragile |
| Glass Shard <img width="64" height="64" alt="glass_shard" src="https://github.com/user-attachments/assets/8ef943fc-6ab7-4f7a-82ec-4830447ac977" /> | `glass_shard` | Material | 0.1 | 2 | Obtained from breaking glass blocks and from breaking the mod's glass items |

---

## Crafting Recipes

All mod recipes are **hidden until your INT reaches the recipe's INT requirement**. This rule is strict for mod recipes (the vanilla game shows recipes 3 levels early). Vanilla recipes are unaffected.

### Materials

| Result | Ingredients | INT | Category |
|---|---|---|---|
| Thin Lens x1 | Nails x1, Flexiglass x1 | 7 | Materials |
| Thick Lens x1 | Nails x2, Flexiglass x2 | 7 | Materials |

### Tools

| Result | Ingredients | INT | Category |
|---|---|---|---|
| Basic Myopia Glasses x1 | Scrap Cube x1, Thin Lens x2, Processed Copper x1, Canvas x1 | 10 | Tools |
| Advanced Myopia Glasses x1 | Scrap Cube x1, Thick Lens x2, Processed Copper x1, Canvas x1, Titanium Sheet x1 | 15 | Tools |
| Glass Sword x1 | Glass Shard x9, Scrap Panel x2 | 12 | Tools |
| Glass Pickaxe x1 | Glass Shard x6, Scrap Panel x3 | 12 | Tools |

---

## Installation

1. Install **BepInEx 5** and **CUCoreLib 1.2+** for the game. (Casualties: Together is optional but fully supported.)
2. Copy the mod files into the game's `BepInEx/plugins` folder:
   - `NearsightedMod.dll`
   - `Nearsighted zh-CN.json` / `Nearsighted EN.json` / `Nearsighted RU.json` (language files, same folder as the DLL)
   - `nearsighted.shaderbundle` (blur shader for the effect, must sit next to the DLL)
3. Launch the game. On first run the configuration file `BepInEx/config/NearsightedMod.cfg` is generated.
   - If an old `Beta_v0.8.0_Nearsighted.cfg` (or older `Beta_v0.7.x_Nearsighted.cfg`) exists and the new config is missing, its settings are migrated automatically once.

---

## Configuration

Config file: `BepInEx/config/NearsightedMod.cfg`

| Section | Key | Default | Description |
|---|---|---|---|
| General | `EnableNearsighted` | true | Enable the myopia system |
| General | `EnableNightvision` | true | Enable the night vision system |
| Multipliers | `NearsightednessTimeMultiplier` | 1.0 | Myopia accumulation time multiplier (lower is faster, 300 s baseline) |
| Multipliers | `NightvisionTimeMultiplier` | 1.0 | Night vision accumulation time multiplier (lower is faster, 120 s baseline) |
| Multipliers | `NearsightednessGainMultiplier` | 1.0 | Myopia gain multiplier |
| Multipliers | `NightvisionGainMultiplier` | 1.0 | Night vision gain multiplier |
| CloseRange | `CloseRangeSet` | 1.0 | Close-range detection range multiplier (10 blocks baseline) |
| Light | `MinLightLevel` | 0.15 | Light threshold: total intensity needed to count as "in light". Lower values make darkness easier to reach (game ambient light is 0 / 0.12 / 0.4 / 0.7) |
| Fragile | `BreakFallDistance` | 10 | Fall height in blocks where glasses, lenses and glass tools start taking damage (1% base loss, rising along a curve) |
| Fragile | `MaxFallDistance` | 20 | Fall height in blocks at which glass items shatter completely |
| Compatibility | `MultiplayerSupport` | true | Enable multiplayer compatibility: resolve the local player body and sync config through CUCoreLib MultiplayerApi |
| Compatibility | `SyncConfigInMultiplayer` | true | Sync config to other players in multiplayer (host wins) |
| Compatibility | `HostOnlyShards` | true | In multiplayer only the host spawns glass shards, avoiding duplicates |
| Compatibility | `PreferLocalPlayerBody` | true | Prefer the local player body resolved by MultiplayerApi in multiplayer |
| Compatibility | `HostOnlyWorldItemDamage` | true | In multiplayer only the host applies fall damage to world items (dropped glasses etc.), avoiding desync |
| Effects | `EnableBlurEffect` | true | Enable the nearsightedness blur post-process |
| Effects | `BlurAtZero` | 15 | Max blur radius at 0 nearsightedness, in pixels |
| Effects | `BlurAtMax` | 50 | Max blur radius at 1.0 nearsightedness, in pixels |
| Effects | `GlobalBlurStart` | 0.66 | Nearsightedness level where full-screen blur starts |
| Effects | `BlackoutStart` | 1.0 | Nearsightedness level where blackout (blindness) starts |
| Effects | `BeamWidth` | 0.3 | Width of the clear vision beam, in UV units |
| Effects | `NightvisionStrength` | 1.0 | Night vision effect strength multiplier |
| Effects | `ClearRadius` | 3 | Radius of the clear circle around the player, in world units |
| UI | `ToggleKey` | F1 | Key that opens/closes the settings panel |
| Update | `CheckForUpdates` | true | Check GitHub Releases for a newer version on startup (console notice only, no auto-update) |

Config descriptions are localized too. After a language switch, the comments in the `.cfg` are rewritten the next time the file is saved.

---

## Console Commands

| Command | Effect |
|---|---|
| `nearsighted nearsightedness_prescription <0.0-2.0>` | Set myopia severity |
| `nearsighted nightvision <0.0-2.0>` | Set night vision level |
| `nearsighted lightlevel <0.01-2.0>` | Adjust the light threshold at runtime |
| `nearsighted falldmg <blocks>` | Apply fragile-item damage for a fall of the given height (debug) |
| `nearsighted trigger_daze` | Trigger a daze episode immediately |
| `nearsighted Current_parameters` | Show myopia, night vision, clear distance, light level and the main light source |
| `nearsighted lights` | List nearby light sources with intensity, radius, distance and contribution |

The command name and subcommand identifiers stay in English so autocomplete keeps working; all output is localized.

---

## Notes

- **CUCoreLib 1.2 or newer is required.** Loading fails if the dependency is missing or too old.
- Casualties: Together (`CasualtiesMP`) is an optional dependency; the mod works in both singleplayer and multiplayer.
- Glasses only work when equipped in the head/eye slot, and block other conflicting items in that slot.
- Missing language files never cause an error; the mod falls back to Chinese.
- If the mod is removed, previously saved vision data is not read or applied. Status keys were renamed in 1.0 to `NearsightedMod_*`, so data saved with 0.8 or earlier is not loaded.
- While the settings panel is open, the character cannot act and myopia does not increase.
- Update checks only print a console/log notice; nothing is downloaded or replaced.
- For the mod's public API, see `Nearsighted API.md`.
- When reporting a problem, attach `BepInEx/LogOutput.log`.

---

## Version

> Current version: **1.0.0**

> Plugin GUID: `NearsightedMod`

> Dependencies: BepInEx 5.x, CUCoreLib 1.2+ (optional: Casualties: Together)

**Would you be willing to support me? Then go ahead and download my mod!**

<img width="128" height="128" alt="42569bf3dccc62b6ac37abf214649fa2" src="https://github.com/user-attachments/assets/d78d4764-e8d8-4551-a4c2-c06382772dcf" />
