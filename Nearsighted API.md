# Nearsighted API

Public API for **Nearsighted** (Casualties: Unknown) — version **1.0.0**.

Other BepInEx plugins can reference `NearsightedMod.dll` and use the static class `Nearsighted.NearsightedApi` to read and modify the myopia / night vision systems, control the settings window, spawn glass shards, and register custom fragile items.

---

## Requirements

| | |
|---|---|
| Game | Casualties: Unknown |
| Loader | BepInEx 5 |
| Mod GUID | `NearsightedMod` |
| Namespace | `Nearsighted` |
| Type | `public static class NearsightedApi` |
| Assembly | `NearsightedMod.dll` |

Depend on it in your plugin class:

```csharp
[BepInPlugin("MyAuthor.MyMod", "My Mod", "1.0.0")]
[BepInDependency("NearsightedMod", "1.0.0")]
[BepInDependency("net.cucorelib", "1.2")]
public class MyPlugin : BaseUnityPlugin
```

If you do not want a hard dependency, you can load the type by reflection:

```csharp
Type api = Type.GetType("Nearsighted.NearsightedApi, NearsightedMod");
```

---

## Quick start

```csharp
using Nearsighted;
using UnityEngine;

public class Example : MonoBehaviour
{
    private void OnEnable()
    {
        NearsightedApi.MyopiaStageChanged += OnMyopiaStageChanged;
    }

    private void OnDisable()
    {
        NearsightedApi.MyopiaStageChanged -= OnMyopiaStageChanged;
    }

    private void Update()
    {
        PlayerCamera camera = PlayerCamera.main;
        if (camera == null || camera.body == null) return;

        Body body = camera.body;
        float myopia = NearsightedApi.GetEffectiveMyopia(body);
        float nightVision = NearsightedApi.GetNightVision(body);
        // myopia and nightVision are both in the 0 - 2 range
    }

    private void OnMyopiaStageChanged(Body body, float value, int stage)
    {
        // stage: 0 normal, 1-3 mild/moderate/severe myopia, 4-6 mild/moderate/severe blindness
    }
}
```

---

## Constants

| Member | Value | Description |
|---|---|---|
| `Version` | `"1.0.0"` | API / mod version the assembly was built with |
| `ThinLensId` | `"thin_lens"` | Thin Lens item id |
| `ThickLensId` | `"thick_lens"` | Thick Lens item id |
| `MyopiaGlassesId` | `"myopia_glasses"` | Basic Myopia Glasses item id |
| `AdvancedMyopiaGlassesId` | `"advanced_myopia_glasses"` | Advanced Myopia Glasses item id |
| `GlassSwordId` | `"glass_sword"` | Glass Sword item id |
| `GlassPickaxeId` | `"glass_pickaxe"` | Glass Pickaxe item id |
| `GlassShardId` | `"glass_shard"` | Glass Shard item id |

---

## Properties

All properties are read-only and reflect the live configuration.

| Property | Type | Description |
|---|---|---|
| `MyopiaEnabled` | `bool` | Myopia system enabled |
| `NightVisionEnabled` | `bool` | Night vision system enabled |
| `IsUiOpen` | `bool` | Settings window is currently open |
| `MyopiaTimeMultiplier` | `float` | Multiplier for myopia accumulation time |
| `NightVisionTimeMultiplier` | `float` | Multiplier for night vision accumulation time |
| `MyopiaGainMultiplier` | `float` | Multiplier for myopia gain |
| `NightVisionGainMultiplier` | `float` | Multiplier for night vision gain |
| `CloseRangeMultiplier` | `float` | Close-range detection range multiplier |
| `MinLightLevel` | `float` | Light intensity threshold for "in light" |
| `GlassesBonus` | `float` | Myopia correction currently applied by worn glasses |
| `CurrentLightLevel` | `float` | Last evaluated light intensity around the player |
| `CurrentLightSource` | `string` | Name of the main light source, empty if none |

---

## Methods

### Vision values

| Signature | Description |
|---|---|
| `float GetMyopia(Body body)` | Stored myopia (0 - 2). Returns 0 if `body` is null. |
| `float GetEffectiveMyopia(Body body)` | Myopia after glasses correction, clamped to 0 - 2. Correction is only subtracted for the local player body. |
| `void SetMyopia(Body body, float value)` | Sets stored myopia, clamped to 0 - 2. |
| `float GetNightVision(Body body)` | Stored night vision (0 - 2). |
| `void SetNightVision(Body body, float value)` | Sets stored night vision, clamped to 0 - current max (2 by default). |
| `bool IsLocalBody(Body body)` | True if `body` is the local player (resolved through CUCoreLib in multiplayer). |

Setting a value updates the CUCoreLib body status immediately; the manager picks it up on the next frame. Stage events are raised when the stage actually changes.

### Settings window

| Signature | Description |
|---|---|
| `void OpenUi()` | Opens the settings window (same as pressing the toggle key). |
| `void CloseUi()` | Closes the settings window. |
| `void ToggleUi()` | Toggles the settings window. |
| `void ResetConfig()` | Resets every setting to its default value and applies it immediately. |

The window uses the `[UI] ToggleKey` config (default `F1`). While open, the character cannot move, attack or use items, and myopia does not accumulate.

### Fragile items

| Signature | Description |
|---|---|
| `bool IsFragileItem(string itemId)` | True if the item is registered as fragile. |
| `bool RegisterFragileItem(string itemId, float fragility)` | Registers a custom item. Returns false for an empty id or non-positive fragility. |
| `bool UnregisterFragileItem(string itemId)` | Removes the registration. Returns false if it was not registered. |

Fragility is a multiplier on fall damage. Built-in values:

| Item id | Fragility |
|---|---|
| `myopia_glasses` | 1.25 |
| `advanced_myopia_glasses` | 0.75 |
| `thin_lens` | 1.3 |
| `thick_lens` | 0.85 |
| `glass_sword` | 0.25 |
| `glass_pickaxe` | 0.25 |

Fall damage starts at `BreakFallDistance` (default 10 blocks) with 1% condition loss and rises on a quadratic curve to 100% at `MaxFallDistance` (default 20 blocks). Carried items are checked only on landings that ragdoll the player; items lying in the world are checked on impact. Both distances are configurable and can be read through the config file; the manager caches them for calculations.

### Glass shards

| Signature | Description |
|---|---|
| `void SpawnGlassShards(Vector2 position, int count)` | Spawns `count` Glass Shard items at `position`. In multiplayer the host spawns and network-registers them. |

Vanilla glass blocks drop a Glass Shard with a 70% chance when the vanilla `glassshards` drop is created. Breaking the mod's glasses, lenses, sword or pickaxe always drops 1 - 4 shards.

---

## Events

| Event | Signature | Description |
|---|---|---|
| `MyopiaStageChanged` | `Action<Body, float, int>` | Raised when the myopia stage changes. `stage` is 0 (normal), 1 - 3 (mild / moderate / severe myopia) or 4 - 6 (mild / moderate / severe blindness). |
| `NightVisionStateChanged` | `Action<Body, float>` | Raised when night vision turns on (above 0.1) or off. |
| `UiVisibilityChanged` | `Action<bool>` | Raised when the settings window opens or closes. |

Events are raised on the Unity main thread. Always unsubscribe in `OnDisable` or `OnDestroy`. Exceptions thrown by subscribers are swallowed so a broken listener cannot break the mod.

---

## Notes and limits

- Call all members from the Unity main thread.
- `GetMyopia` / `GetNightVision` create the status entry through CUCoreLib if it does not exist yet for the body.
- Values are stored in the save under the status keys `NearsightedMod_prescription` and `NearsightedMod_nightvision`.
- In multiplayer the host config wins; client settings may be overwritten when a session starts.
- `RegisterFragileItem` changes the live dictionary, so it can be called at any time; re-register after scene reloads if needed.
- Item instances referenced by `Body` follow the game's own networking rules; the API does not add item-level condition sync.

---

## References

- Repository: https://github.com/DLMXFaster/Nearsighted
- Nexus Mods: https://www.nexusmods.com/scavprototype/mods/1169
- CUCoreLib: required dependency (`net.cucorelib`, 1.2+)
