using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Main save data structure that contains all game state.
/// Serialized to JSON and saved to disk.
/// </summary>
[Serializable]
public class SaveData
{
    [Header("Metadata")]
    public string version = "1.0";
    public string saveDate;
    public float playTime; // Total playtime in seconds
    public int saveSlot;

    [Header("Player State")]
    public PlayerSaveData playerData;

    [Header("World State")]
    public WorldSaveData worldData;

    public SaveData()
    {
        saveDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        playerData = new PlayerSaveData();
        worldData = new WorldSaveData();
    }
}

[Serializable]
public class PlayerSaveData
{
    [Header("Health & Stats")]
    public int currentHealth;
    public int maxHealth;
    public float currentHunger;
    public float maxHunger;

    [Header("Position & Rotation")]
    public Vector3 position;
    public Quaternion rotation;

    [Header("Inventory")]
    public int ammo;
    public int food;
    public int bandages;

    [Header("Weapons")]
    public bool hasPistol;
    public bool pistolEquipped;
    public int pistolMagazineAmmo;
    public int pistolReserveAmmo;
}

[Serializable]
public class WorldSaveData
{
    [Header("Day/Night Cycle")]
    public float dayNightTime; // Current time in the cycle
    public int dayNightPhase; // 0=Day, 1=Dusk, 2=Night, 3=Dawn

    [Header("Pickups")]
    public List<string> collectedPickups = new List<string>(); // Unique IDs of collected pickups

    [Header("Zombies")]
    public List<ZombieSaveData> zombies = new List<ZombieSaveData>();

    // Future: barricades, spawn zones, etc.
}

[Serializable]
public class ZombieSaveData
{
    public string uniqueID;
    public Vector3 position;
    public Quaternion rotation;
    public int currentHealth;
    public bool isDead;
    public bool isAggro;
}


