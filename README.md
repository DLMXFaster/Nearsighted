# Nearsighted
<img width="1280" height="640" alt="349af8fa-ebca-4e73-9361-90a7c6d1578a" src="https://github.com/user-attachments/assets/ce9bb62e-4ece-401f-85d4-ef8a4eabde17" />

## Introduction
This mod introduces myopia and night vision mechanics to *Casualties: Unknown*, deepening survival gameplay by simulating how in-game actions affect your vision over time. Your visual acuity will gradually shift based on your behavior, and you can craft corrective eyewear from gathered materials to counteract the effects of myopia. The mod also adds new optical crafting materials and wearable glasses, all fully integrated with the game's crafting system and save persistence.

## Key Features
- **Myopia System**: Spending extended periods focusing on close-range objects steadily increases myopia severity, reducing visual clarity and maximum viewing distance. At higher severity levels, myopia imposes penalties such as reduced happiness and head discomfort; extreme cases can trigger episodes of daze.
- **Night Vision System**: Staying in dark environments for prolonged periods gradually improves your night vision, enhancing visibility in low light. This ability fades when you return to bright surroundings. Severe myopia reduces your maximum night vision capacity.
- **Craftable Equipment**: Two tiers of corrective glasses can be crafted from collected materials. Wearing glasses reduces your effective myopia severity, with higher-tier glasses providing greater correction.
- **Highly Configurable**: Toggle the myopia and night vision systems independently, and fine-tune progression speed, multipliers, and detection ranges via the configuration file.
- **Console Commands**: Adjust vision values, check current stats, or trigger effects directly through the in-game console for debugging and custom gameplay.
- **Save Persistence**: Myopia severity and night vision progress are saved with your game save file and will persist across play sessions.

## New Items
### Materials
- **Thin Lens**: A precision-ground glass lens, used as a core component for basic optical gear.<img width="32" height="32" alt="thin_lens" src="https://github.com/user-attachments/assets/f0ad494e-6340-43df-9063-38f9209e096d" />


- **Thick Lens**: A thicker glass lens with enhanced optical properties, used to craft high-performance eyewear.<img width="32" height="32" alt="thick_lens" src="https://github.com/user-attachments/assets/80063e8b-c5ad-4c6f-9932-9a8177f2d9ee" />



### Equipment
- **Basic Myopia Glasses**: Entry-level corrective glasses. Reduces effective myopia severity by 0.5 points, ideal for mild myopia. Worn in the head/eye slot.<img width="32" height="32" alt="glasses" src="https://github.com/user-attachments/assets/0e78561d-0ad2-48f9-9278-67e615e21847" />

- **Advanced Myopia Glasses**: High-grade corrective glasses. Reduces effective myopia severity by 1.0 points, effectively counteracting blur from moderate to severe myopia. Worn in the head/eye slot.<img width="32" height="32" alt="advanced_glasses" src="https://github.com/user-attachments/assets/43c0e203-ad65-423a-88a5-a1414a3c7482" />


## Crafting Recipes
All recipes are unlocked by default and can be crafted under their respective categories.

### Material Recipes
| Item Name | Required Materials | INT Requirement | Crafting Category |
|-----------|--------------------|-----------------|-------------------|
| Thin Lens | Nails ×1, Flexiglass ×1 | 7 | Materials |
| Thick Lens | Nails ×2, Flexiglass ×2 | 7 | Materials |
| Wood Roll | None | 0 | Materials |

### Equipment Recipes
| Item Name | Required Materials | INT Requirement | Crafting Category |
|-----------|--------------------|-----------------|-------------------|
| Basic Myopia Glasses | Scrap Cube ×1, Thin Lens ×2, Processed Copper ×1, Canvas ×1 | 10 | Tools |
| Advanced Myopia Glasses | Scrap Cube ×1, Thick Lens ×2, Processed Copper ×1, Canvas ×1, Titanium Sheet ×1 | 15 | Tools |

## Installation
1. Make sure you have BepInEx and the CUCoreLib library installed for the game.
2. Place the mod files into the `BepInEx/plugins` folder inside your game directory.
3. Launch the game. The mod will load automatically, and a configuration file will be generated in `BepInEx/config` on first run.

## Configuration
The configuration file is located at `BepInEx/config/Beta_v0.7.0_Nearsighted.cfg`. Available settings include:
- **General toggles**: Enable or disable the myopia system and night vision system separately.
- **Multiplier settings**: Adjust the time required for vision changes and the rate at which myopia/night vision progresses.
- **Range settings**: Modify the distance threshold used to determine "close-range" vision.

## Console Commands
Use the `nearsighted` command in the in-game console to manage the mod. Supported subcommands:
- `nearsighted nearsightedness_prescription [value]`: Sets your myopia severity to the given value (range: 0.0 – 2.0).
- `nearsighted nightvision [value]`: Sets your night vision level to the given value (range: 0.0 – 2.0).
- `nearsighted trigger_daze`: Immediately triggers a daze episode.
- `nearsighted Current_parameters`: Displays your current myopia severity, night vision level, and maximum clear vision distance.

## Notes
- This mod requires CUCoreLib to function. Please ensure the correct version of the dependency is installed.
- Glasses only work when equipped in the head/eye slot. You cannot equip other conflicting items in the same slot while wearing glasses.
- Vision status data stored in saves will no longer be loaded or applied if the mod is removed.
- The mod is currently in Beta and may have minor compatibility issues.

## Version
Current version: Beta v0.7.0
<img width="1920" height="1080" alt="Cover image" src="https://github.com/user-attachments/assets/41e0dcbc-f1b0-43ce-ba28-74013a44efa9" />
