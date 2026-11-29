# Nearsighted

Nearsighted is a dynamic vision simulation mod for Casualties: Unknown. It introduces a realistic myopia (nearsightedness) system, an adaptive night vision mechanic, and functional wearable items to manage your eyesight. 
<img width="1280" height="640" alt="image" src="https://github.com/user-attachments/assets/3c373ee4-f0d3-4607-806c-de04d3a04a5b" />

This repository provides two distinct versions of the mod to suit different gameplay preferences: the **Full Version** and the **Pure Render Version**.

## Versions

### 1. Full Version (Gameplay Integration)
The complete experience, designed for hardcore survival gameplay. This version deeply integrates with the game's mechanics.
- **Dynamic Myopia**: Vision is simulated using a flashlight-like cone that originates from the player and is blocked by walls, creating dynamic shadows.
- **Accumulation**: Nearsightedness builds up over time when the player is in close proximity to their cursor. Staring at light sources accelerates this process, while sleeping resets the timer.
- **Physiological Penalties**: Once severe myopia is reached, the player suffers from continuous mood drops and severe headaches. 
- **Daze Symptom**: At severe stages, there is a chance every minute for the player to randomly fall into a ragdoll state (daze) due to visual disorientation. The severity and chance increase with myopia.
- **Night Vision**: Accumulates in darkness and brightens the screen. However, high myopia significantly reduces the maximum potential of night vision.
- **Items and Crafting**: Adds craftable lenses and two types of glasses (Standard and Advanced) to temporarily reduce myopia. Glasses occupy the eye slot and conflict with other eyewear.
- **Save Integration**: Myopia and Night Vision values are stored directly within the game save file.

### 2. Pure Render Version (Visuals Only)
A lightweight version that focuses entirely on the visual effects without touching gameplay balance. 
- **No Items**: Removes all items, recipes, and crafting materials.
- **No Debuffs**: Removes mood drops, headaches, and the ragdoll daze symptom.
- **No Auto-Accumulation**: Vision values do not increase over time.
- **Global Config Save**: Instead of saving into the game save file, the values are permanently stored in the BepInEx configuration file. This acts as a global visual override.

## Dependencies
- BepInEx 5.x
- CUCoreLib (Required for the Full Version, optional for the Pure Render Version)

## Installation
**CRITICAL**: Do not place both versions of the mod in your plugins folder at the same time, as they will conflict and cause rendering issues.

1. Ensure BepInEx is installed.
2. Choose your desired version (`Nearsighted_Full.dll` or `Nearsighted_Pure.dll`).
3. Place the selected DLL and the `nearsighted.shaderbundle` file into the `BepInEx/plugins/` directory.
4. Launch the game.

## Configuration
Depending on the version installed, a configuration file will be generated in `BepInEx/config/`.
- `EnableNearsighted`: Toggle the myopia visual system.
- `EnableNightvision`: Toggle the night vision visual system.
- `NearsightednessGainMultiplier` (Full Version only): Adjust the rate of myopia accumulation.
- `NightvisionGainMultiplier` (Full Version only): Adjust the rate of night vision accumulation.
- `NotDebuff_Nearsightedness` (Pure Version only): Current global myopia value.
- `NotDebuff_Nightvision` (Pure Version only): Current global night vision value.

## Console Commands
Both versions register a custom command in the game console.
- `nearsighted nearsightedness_prescription <0.0 - 2.0>`: Sets the player's current myopia value.
- `nearsighted nightvision <0.0 - 2.0>`: Sets the player's current night vision value.
- `nearsighted trigger_daze` (Full Version only): Forcibly triggers the ragdoll daze symptom and lowers consciousness.

## Crafting Recipes (Full Version Only)
Glasses can be crafted at a workbench under the Utilities category.

**Lens (Material)**
- 2x Nails
- 1x Flexible Glass

**Standard Glasses**
- 2x Lens
- 1x Scrap Cube
- 1x Processed Copper
- 1x Canvas

**Advanced Glasses**
- 2x Lens
- 1x Scrap Cube
- 1x Processed Copper
- 1x Canvas
- 1x Titanium Sheet

## Author
DLMXFaster
