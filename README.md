# Nearsighted

Nearsighted is a dynamic vision simulation mod for Casualties: Unknown. It introduces a myopia (nearsightedness) system, an adaptive night vision system, and functional wearable items to manage your eyesight.

## Features

### Dynamic Myopia
- The player's field of vision is simulated via a flashlight-like cone. The beam originates from the player, points towards the mouse cursor, and is blocked by solid obstacles.
- When the player stays within a close range (default: 17 blocks) for an extended period, the nearsightedness value begins to accumulate.
- Staring at a light source (such as a flashlight) accelerates the accumulation rate.
- Sleeping completely resets the accumulation timer.
- As the nearsightedness value increases, the maximum vision distance decreases, and the screen blur intensifies.
- At 1.0, the entire screen becomes heavily blurred.
- Beyond 1.0 (Severe Blindness), a vignette effect begins to close in, shrinking the visible area until the player is completely blind at 2.0.

### Adaptive Night Vision
- When the player spends time in the dark (without holding a light source), a night vision value begins to accumulate.
- Higher night vision values significantly brighten the screen and add a blooming effect to light sources.
- Leaving the darkness causes the night vision value to decay.
- High levels of myopia (above 0.7) negatively affect night vision, reducing its maximum potential.

### Glasses Items
- **Standard Glasses**: Reduces the current nearsightedness value by 0.5 while worn.
- **Advanced Glasses**: Reduces the current nearsightedness value by 1.0 while worn.
- Both glasses can be equipped to the head slot or held in hands.

## Dependencies
- BepInEx 5.x
- CUCoreLib

## Installation
1. Ensure BepInEx and CUCoreLib are installed correctly.
2. Place `Nearsighted.dll` and `nearsighted.shaderbundle` into the `BepInEx/plugins/` directory.
3. Launch the game.

## Configuration
Upon first launch, a configuration file is generated at `BepInEx/config/com.DLMXFaster.nearsighted.cfg`.
- `EnableNearsighted`: Toggle the myopia system on or off.
- `EnableNightvision`: Toggle the night vision system on or off.
- `NearsightednessGainMultiplier`: Adjust the rate at which myopia accumulates.
- `NightvisionGainMultiplier`: Adjust the rate at which night vision accumulates.

## Console Commands
The mod registers its own commands within the game console.

- `nearsighted nearsightedness_prescription <0.0 - 2.0>`
  Sets the player's current myopia value and resets the accumulation timer.
- `nearsighted nightvision <0.0 - 2.0>`
  Sets the player's current night vision value.

## Crafting Recipes
Glasses can be crafted at a workbench under the Utilities category.

**Standard Glasses**
- 2x Flexible Glass
- 1x Processed Copper
- 1x Canvas

**Advanced Glasses**
- 2x Flexible Glass
- 1x Processed Copper
- 1x Canvas
- 1x Titanium Sheet

## Author
DLMXFaster
