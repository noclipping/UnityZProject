# 🧟 Zombie Survival FPS

A **single‑player, first‑person zombie survival shooter** built in **Unity 2020.3 (LTS)**. The game emphasizes **progressive danger**, **resource scarcity**, and **systemic survival pressure** rather than arcade‑style wave defense.

This README reflects the **current state of the project** after recent system overhauls (weapons, pickups, AI tuning, day/night cycle, debugging tools, and editor workflow changes).

---

## 🎯 Core Design Pillars

- **Linear world progression** (edge of city → deeper, more dangerous areas)
- **Persistent world zombies** (not infinite wave spawns)
- **Day/Night cycle** that meaningfully changes difficulty
- **Player pressure systems**:

  - Ammo scarcity
  - Health management
  - Hunger (implemented)
  - Noise attracting enemies

- **System‑first development** before large‑scale content

---

## 🕹️ Player Systems

### First‑Person Controller

- Rigidbody‑based FPS controller
- Walking, sprinting, jumping, crouching
- Head‑bob with state‑based tuning (walk / sprint / crouch)
- Camera recoil driven by weapons

### Health & Hunger

- Player has:

  - **Health** (damage, healing via bandages)
  - **Hunger** (food pickups restore hunger, drains over time, causes health damage when empty)

- **Health System Features:**

  - Full-screen red flash on damage
  - Directional hit indicator (shows attack direction)
  - Camera shake on damage
  - Hit stop effect
  - Low-health vignette with heartbeat pulse
  - Color-coded health bar (green → yellow → red)
  - Invincibility frames after damage

- UI sliders + text feedback
- Death handled via scene reload

### Inventory

- Tracks:

  - Ammo (reserve)
  - Food
  - Bandages

- Pickups correctly apply even if weapon is not yet acquired

---

## 🔫 Weapon System

### WeaponManager

- Manages active weapon (pistol / knife)
- **Weapon gating**: Knife equipped by default, pistol must be acquired via pickup
- Handles switching logic with cooldown
- Supports pickup animations (weapon raises from below screen)
- Controls ammo UI visibility (only shows when pistol equipped)

### HitscanGun

- Camera‑centered hitscan shooting
- Bullets always travel from **player view center** (crosshair), not physical muzzle
- Features:

  - Fire rate & automatic / semi‑auto
  - Reloading (manual & auto)
  - Magazine + reserve ammo
  - Camera recoil
  - Spam‑based spread
  - Muzzle flash & muzzle light prefabs
  - Impact VFX (blood / concrete)

### Knife

- Melee weapon
- Shares weapon switching flow with firearm

---

## 🧟 Zombie AI

Zombies are modular and component‑driven.

### Core Behaviors

- **Idle Wander** – roaming when unaware
- **Detection** – vision‑based player detection with spotting system (accumulates over time)
- **Hearing** – reacts to player noise events (can force aggro)
- **Chase** – NavMesh‑based pursuit (only when aggro)
- **Attack** – melee damage when in range (animation event triggers damage)

### Damage System

- **Hitbox System**: Separate colliders for head/body
  - Head hits apply damage multiplier (headshots)
  - Body hits use base damage
  - Raycast-based detection ensures accurate hit registration

### Animation & Audio

- Animator driver for state sync
- Contextual audio (idle, chase, attack, pain, death)
- Death animation with script disabling and cleanup

---

## 🌗 Day / Night System

### DayNightCycle

- Drives a real‑time **sun rotation** using the scene’s Directional Light
- Configurable:

  - Day length
  - Night length
  - Transition speed (day → night → day)

### ZombieNightTuning

- Subscribes to DayNightCycle events
- Automatically scales zombie stats at night:

  - Movement speed
  - Detection range
  - Hearing sensitivity
  - Attack damage

Nighttime is **significantly more dangerous** by design.

---

## 🔊 Noise System

### PlayerNoiseEmitter

- Emits noise events for:

  - **Gunshots** – loud, long-range (configurable radius)
  - **Movement** – tiered by speed:
    - Crouch/slow movement (minimal radius)
    - Walking (medium radius)
    - Sprinting (larger radius)

### NoiseSystem

- Central broadcaster for noise events (event-driven architecture)
- Zombies within range respond via hearing components
- Supports custom noise emission for future systems

### NoiseDebugDrawer

- Optional gizmo visualization for debugging noise radius

---

## 🧰 Debug & Developer Tools

### DebugCheats

Togglable debug mode during play (F1 to toggle):

- Force **Day / Night** (F5/F6)
- Give ammo (F2) / Refill magazine (F3)
- Heal / Full heal (F4/F9)
- Spawn zombie at **camera look position** (F7)
- Reload scene (B)

Designed to accelerate iteration without polluting gameplay code.

---

## 🎥 Visual Systems

### Lighting

- Uses default **Directional Light** as sun
- Fully realtime lighting (no baked dependency)
- Flashlight:

  - Toggleable via key input
  - Uses point light attached to player

> Note: Some imported particle assets exhibit brief cyan/blue reflections due to emissive + skybox interaction. This is a known visual artifact and is deferred for polish.

### VFX

- Muzzle flashes
- Muzzle light bursts
- Bullet impact effects
- Blood splatter

---

## 📁 Project Structure (Key Scripts)

**Note:** All scripts are in `Assets/Scripts/` (flat structure, no subfolders).

```
Assets/
├── Scripts/
│   ├── Player Systems
│   │   ├── PlayerHealth.cs          (health, damage feedback, UI)
│   │   ├── PlayerHunger.cs          (hunger drain, starvation damage)
│   │   ├── PlayerInventory.cs       (food, bandages, ammo counters)
│   │   ├── PlayerNoiseEmitter.cs    (footsteps, gunshot noise)
│   │
│   ├── Weapons
│   │   ├── WeaponManager.cs         (weapon ownership, switching)
│   │   ├── HitscanGun.cs            (firearm logic, recoil, spread)
│   │   ├── KnifeWeapon.cs           (melee weapon)
│   │
│   ├── Pickups
│   │   ├── Pickup.cs                (ammo, food, bandage)
│   │   ├── Pickup_Pistol.cs         (weapon acquisition)
│   │
│   ├── Zombies
│   │   ├── ZombieIdleWander.cs      (roaming behavior)
│   │   ├── ZombieDetection.cs       (vision-based detection)
│   │   ├── ZombieHearing.cs         (noise-based detection)
│   │   ├── ZombieChase.cs           (NavMesh pursuit)
│   │   ├── ZombieAttack.cs          (melee combat)
│   │   ├── ZombieAnimatorDriver.cs  (animation state sync)
│   │   ├── ZombieAudio.cs           (contextual audio)
│   │   ├── ZombieNightTuning.cs     (nighttime stat scaling)
│   │
│   ├── Shared Systems
│   │   ├── Health.cs                (generic health component)
│   │   ├── Hitbox.cs                (damage multipliers: head/body)
│   │
│   ├── World Systems
│   │   ├── DayNightCycle.cs         (sun rotation, time management)
│   │   ├── NoiseSystem.cs           (centralized noise events)
│   │   ├── NoiseDebugDrawer.cs      (debug visualization)
│   │   ├── FlashlightToggle.cs      (flashlight control)
│   │
│   ├── Debug & Utilities
│   │   ├── DebugCheats.cs           (developer hotkeys)
│   │   ├── SceneReloader.cs         (scene restart on death)
│   │
│   ├── Loading & Pre-warming
│   │   ├── SceneLoader.cs           (loading screen & pre-warming system)
│   │   ├── IPreWarmable.cs          (interface for custom pre-warming)
│   │   ├── PreWarmExample.cs       (example implementation)
│   │
│   └── (FirstPersonController is in ModularFirstPersonController asset folder)
```

---

## 🛠️ Editor & Workflow Notes

- Unity Version: **2020.3.24f1 (LTS)**
- Script Editor: **Cursor** (Unity auto‑detect integration)
- Compilation handled entirely by Unity
- Visual Studio no longer required for editing

---

## 🧭 Next Planned Systems

### Zombie Spawn Zone System

**Editor-placed spawn zones** for precise zombie spawning control:

- **Visual Zone Editing**: Each spawn zone is a GameObject with a Collider (Box/Sphere) that defines the spawn area, visible and editable in the Unity Editor
- **Per-Zone Configuration**: Each zone operates independently with its own settings
- **Day/Night Settings**: Separate spawn configurations for day and night:
  - Spawn amount (how many zombies per spawn wave)
  - Max alive (maximum zombies allowed in this zone at once)
  - Spawn frequency (seconds between spawn attempts)
  - Speed multiplier (zone progression - makes zombies faster in deeper areas)
  - Damage multiplier (zone progression - makes zombies deal more damage in deeper areas)
- **Spawn Modes**: Each zone can be configured as:
  - Day Only (spawns only during day)
  - Night Only (spawns only during night)
  - Both (spawns during both day and night with different settings)
- **Zone Progression**: Multipliers allow creating difficulty progression (edge of city = 1.0x, deeper areas = 1.5x, 2.0x, etc.)
- **Automatic Integration**: Zones subscribe to `DayNightCycle.OnNightChanged` to automatically switch between day/night settings

**Design Benefits:**
- Scalable: Add/remove zones easily without code changes
- Precise: Full control over where and how zombies spawn
- Flexible: Each zone can have completely different behavior
- Editor-friendly: Visual placement and configuration
- Supports progression: Multipliers create difficulty scaling by location

### Other Planned Systems

- ✅ **Save/Load system** - **COMPLETE** (saves player state, inventory, pickups, zombies, day/night cycle)
- Barricading buildings at night
- Safe zones / interiors
- Loot tier progression
- Inventory grid UI
- Audio + lighting polish
- Ragdoll physics (currently deferred)

---

## 🔄 Loading & Pre-warming System

### SceneLoader (Simple Pre-warming)

Handles pre-warming expensive operations to prevent hitches:

- **Optional Loading Screen**: Can be enabled/disabled
- **Automatic Pre-warming**:
  - Death screen UI (initializes shaders/materials)
  - All particle systems in scene
  - All UI elements (Canvas initialization)
- **Custom Pre-warming**: Objects implementing `IPreWarmable` interface

**Note:** For proper loading screens with progress tracking, use `AsyncSceneLoader` instead.

### AsyncSceneLoader (Proper Solution)

Industry-standard async scene loading with progress tracking:

- **Async Scene Loading**: Uses `SceneManager.LoadSceneAsync()` for smooth loading
- **Progress Tracking**: Shows actual loading progress (0-100%)
- **Dedicated Loading Scene**: Requires a separate loading scene
- **No Stutters**: Scene activates only when fully loaded

**Setup Required:**

1. Create a "LoadingScene" with AsyncSceneLoader component
2. Add loading screen UI (panel, progress bar, spinner)
3. Call `AsyncSceneLoader.LoadSceneWithLoadingScreen("SceneName")` from menu

### IPreWarmable Interface

For objects that need custom pre-warming:

```csharp
public class MyNewObject : MonoBehaviour, IPreWarmable
{
    public IEnumerator PreWarm()
    {
        gameObject.SetActive(true);
        yield return null; // let it initialize
        gameObject.SetActive(false);
    }
}
```

**Best Practices:**

- Most objects work automatically (particles, UI, renderers)
- Special cases: implement `IPreWarmable` interface
- Runtime-spawned objects: warm on instantiation (like pistol does)
- For shader compilation: Use ShaderVariantCollection (Project Settings → Graphics)

---

## 📌 Project Status

The project is currently in **core systems solidification phase**.
All foundational gameplay loops (movement, combat, AI, time, survival pressure) are functional and extensible.

**Completed Systems:**

- Game loop (main menu → gameplay → death → restart)
- Loading screen with pre-warming
- Performance optimizations
- **Save/Load system** - Full persistence of player state, inventory, pickups, zombies, and day/night cycle

Content expansion comes next.
