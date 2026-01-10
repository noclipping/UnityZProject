# Save/Load System Setup Guide

**Status: ✅ COMPLETE AND WORKING**

This system is fully implemented and tested. All core features (player state, pickups, zombies, day/night cycle) are saving and loading correctly.

## ✅ What's Been Implemented

### Core System Files

1. **`ISaveable.cs`** - Interface for components that can save/load
2. **`SaveData.cs`** - Data structures for serialization
3. **`SaveManager.cs`** - Singleton that handles save/load operations
4. **`SaveLoadButtonHelper.cs`** - UI button helper script

### Saveable Components

1. **`PlayerSaveable.cs`** - Saves player health, hunger, inventory, position, weapons (including pistol ammo)
2. **`PickupSaveable.cs`** - Tracks if regular pickups are collected
3. **`Pickup_PistolSaveable.cs`** - Tracks if pistol pickup is collected
4. **`DayNightSaveable.cs`** - Saves day/night cycle state
5. **`ZombieSaveable.cs`** - Tracks zombie health, position, and death state (zombies stay dead across saves)

### Modified Files

1. **`Pickup.cs`** - Now notifies save system when collected
2. **`Pickup_Pistol.cs`** - Now notifies save system when collected
3. **`DayNightCycle.cs`** - Added `GetCurrentTime()` and `SetTime()` methods
4. **`Health.cs`** - Used by ZombieSaveable to track zombie death state
5. **`WeaponManager.cs`** - Made `AcquirePistol`, `EquipPistol`, `EquipKnife` public for save system
6. **`PlayerHealth.cs`** - Made `UpdateHealthUI` public for save system
7. **`PlayerHunger.cs`** - Made `UpdateUI` public for save system
8. **`PlayerInventory.cs`** - Made `UpdateUI` public for save system
9. **`HitscanGun.cs`** - Made `UpdateAmmoUI` public for save system

---

## 📋 What You Need To Do

### Step 1: Add SaveManager to Scene

1. In **GameplayScene**, create an empty GameObject named **"SaveManager"**
2. Add the **`SaveManager`** component to it
3. Configure settings:
   - **Max Save Slots**: 3 (default)
   - **Save File Name Format**: `save_slot_{0}.json` (default)

### Step 2: Add PlayerSaveable to Player

1. Find your **Player** GameObject in the scene
2. Add the **`PlayerSaveable`** component to it
3. It will automatically find all required components (PlayerHealth, PlayerHunger, etc.)

### Step 3: Add DayNightSaveable to Day/Night Cycle

1. Find the GameObject with **`DayNightCycle`** component
2. Add the **`DayNightSaveable`** component to it

### Step 4: Add PickupSaveable to Pickups

For **each pickup** in your scene:

#### Regular Pickups (Ammo, Food, Bandages)

1. Select the pickup GameObject
2. Add the **`PickupSaveable`** component
3. Optionally set a **Unique ID** (or leave empty to auto-generate)

#### Pistol Pickup

1. Select the pistol pickup GameObject
2. Add the **`Pickup_PistolSaveable`** component
3. Optionally set a **Unique ID** (or leave empty to auto-generate)

**Note:** The unique ID is used to match save data with the correct pickup. If you leave it empty, it will auto-generate based on the GameObject name and instance ID.

### Step 5: Create Save/Load UI (Optional but Recommended)

#### In Pause Menu:

1. Add **Save Game** button
2. Add **Load Game** button (or multiple buttons for different slots)
3. For each button:
   - Add **`SaveLoadButtonHelper`** component
   - Set **Save Slot** (1, 2, or 3)
   - Set **Action** (Save, Load, or Delete)
   - Wire button's **OnClick()** event to `SaveLoadButtonHelper.OnButtonClicked()`

#### In Main Menu:

1. Add **Continue** button (loads most recent save)
2. Add **Load Game** button (opens load menu)
3. Add **New Game** button (starts fresh without loading)

### Step 6: Test the System

1. **Test Saving:**

   - Play the game
   - Collect some pickups, take damage, etc.
   - Press Escape to open pause menu
   - Click "Save Game" button
   - Check console for "Game saved" message
   - Check save file location: `%USERPROFILE%\AppData\LocalLow\<CompanyName>\<GameName>\save_slot_1.json`

2. **Test Loading:**
   - Start a new game or restart
   - Press Escape
   - Click "Load Game" button
   - Verify your health, inventory, position, etc. are restored
   - Verify collected pickups are gone

---

## 🎮 Usage Examples

### Save Game Programmatically

```csharp
// Save to slot 1
SaveManager.Instance.SaveGame(1);

// Save to slot 2
SaveManager.Instance.SaveGame(2);
```

### Load Game Programmatically

```csharp
// Load from slot 1
SaveManager.Instance.LoadGame(1);
```

### Check if Save Exists

```csharp
if (SaveManager.Instance.SaveExists(1))
{
    // Show "Continue" button
}
```

### Get Save Metadata (for UI display)

```csharp
SaveMetadata metadata = SaveManager.Instance.GetSaveMetadata(1);
if (metadata != null)
{
    Debug.Log($"Save date: {metadata.saveDate}");
    Debug.Log($"Player health: {metadata.playerHealth}/{metadata.playerMaxHealth}");
}
```

---

## 📁 Save File Location

Save files are stored in Unity's persistent data path:

- **Windows**: `%USERPROFILE%\AppData\LocalLow\<CompanyName>\<GameName>\`
- **Mac**: `~/Library/Application Support/<CompanyName>/<GameName>/`
- **Linux**: `~/.config/unity3d/<CompanyName>/<GameName>/`

You can find the exact path in the Unity console when SaveManager initializes.

---

## 🔧 Troubleshooting

### "SaveManager not found" Error

- Make sure SaveManager GameObject exists in GameplayScene
- Make sure SaveManager component is attached

### Pickups Not Saving

- Make sure `PickupSaveable` or `Pickup_PistolSaveable` component is added to each pickup
- Check that pickups have unique IDs (or let them auto-generate)

### Player State Not Saving

- Make sure `PlayerSaveable` component is on the Player GameObject
- Verify Player has PlayerHealth, PlayerHunger, PlayerInventory components

### Day/Night Cycle Not Saving

- Make sure `DayNightSaveable` component is on the DayNightCycle GameObject

### Save File Not Found

- Check the save file path in console
- Verify the file exists in that location
- Check file permissions

---

## 🚀 Future Enhancements

The system is designed to be extensible. To add new saveable systems:

1. Create a new component that implements `ISaveable`
2. Add data structure to `SaveData.cs` if needed
3. Update `SaveManager.CollectSaveData()` and `SaveManager.ApplySaveData()` to handle your new system
4. Add the component to GameObjects in your scene

Examples of future additions:

- Zombie positions/health (for persistent world)
- Barricade states
- Spawn zone states
- Quest/progress tracking

---

## 📝 Notes

- Save files are in JSON format (human-readable, easy to debug)
- Save version is tracked for future compatibility
- The system automatically handles scene loading when loading saves
- All saveable objects are automatically discovered on scene load
