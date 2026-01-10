using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton manager that handles saving and loading game state.
/// Persists across scenes using DontDestroyOnLoad.
/// </summary>
public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    [Header("Save Settings")]
    [Tooltip("Number of save slots available")]
    public int maxSaveSlots = 3;

    [Tooltip("Save file name format. {0} will be replaced with slot number.")]
    public string saveFileNameFormat = "save_slot_{0}.json";

    [Header("Zombie Spawning")]
    [Tooltip("Zombie prefab used for re-spawning runtime-spawned zombies on load. Should match the one in DebugCheats.")]
    public GameObject zombiePrefab;

    private const string SAVE_VERSION = "1.0";
    private string saveDirectory;

    // Track all saveable objects in the current scene
    private List<ISaveable> saveableObjects = new List<ISaveable>();

    // Track collected pickups (even after they're destroyed)
    private HashSet<string> collectedPickupIDs = new HashSet<string>();

    // Track dead zombies (even after they're destroyed)
    private Dictionary<string, ZombieSaveData> deadZombies = new Dictionary<string, ZombieSaveData>();

    // Track zombies we're currently spawning to prevent duplicates
    private HashSet<string> spawningZombieIDs = new HashSet<string>();

    void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeSaveDirectory();
            Debug.Log($"[SaveManager] Awake: Created singleton instance on {gameObject.name}");
        }
        else if (Instance != this)
        {
            Debug.Log($"[SaveManager] Awake: Duplicate instance detected on {gameObject.name}, destroying it");
            Destroy(gameObject);
            return;
        }
        else
        {
            Debug.Log($"[SaveManager] Awake: Instance already set, this is the same object");
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void InitializeSaveDirectory()
    {
        // Use Unity's persistent data path (works on all platforms)
        saveDirectory = Application.persistentDataPath;
        Debug.Log($"[SaveManager] Save directory: {saveDirectory}");

        // Ensure directory exists
        if (!Directory.Exists(saveDirectory))
        {
            Directory.CreateDirectory(saveDirectory);
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Refresh saveable objects list when scene loads
        RefreshSaveableObjects();
    }

    /// <summary>
    /// Finds all ISaveable objects in the current scene.
    /// </summary>
    void RefreshSaveableObjects()
    {
        saveableObjects.Clear();
        var allObjects = FindObjectsOfType<MonoBehaviour>();
        foreach (var obj in allObjects)
        {
            if (obj is ISaveable saveable)
            {
                saveableObjects.Add(saveable);
            }
        }
        Debug.Log($"[SaveManager] Found {saveableObjects.Count} saveable objects");
    }

    /// <summary>
    /// Marks a pickup as collected. Call this when a pickup is collected.
    /// This ensures collected pickups are saved even after they're destroyed.
    /// </summary>
    public void MarkPickupCollected(string pickupID)
    {
        if (!string.IsNullOrEmpty(pickupID))
        {
            collectedPickupIDs.Add(pickupID);
            Debug.Log($"[SaveManager] Marked pickup as collected: {pickupID}");
        }
    }

    /// <summary>
    /// Marks a zombie as dead. Call this when a zombie dies.
    /// This ensures dead zombies are saved even after they're destroyed.
    /// </summary>
    public void MarkZombieDead(string zombieID, ZombieSaveData zombieData)
    {
        if (!string.IsNullOrEmpty(zombieID) && zombieData != null)
        {
            zombieData.uniqueID = zombieID;
            zombieData.isDead = true;
            deadZombies[zombieID] = zombieData;
            Debug.Log($"[SaveManager] Marked zombie as dead: {zombieID}");
        }
    }

    /// <summary>
    /// Gets the file path for a specific save slot.
    /// </summary>
    string GetSaveFilePath(int slot)
    {
        string fileName = string.Format(saveFileNameFormat, slot);
        return Path.Combine(saveDirectory, fileName);
    }

    /// <summary>
    /// Saves the current game state to the specified slot.
    /// </summary>
    public bool SaveGame(int slot)
    {
        if (slot < 1 || slot > maxSaveSlots)
        {
            Debug.LogError($"[SaveManager] Invalid save slot: {slot}. Must be between 1 and {maxSaveSlots}");
            return false;
        }

        try
        {
            // Refresh saveable objects to ensure we have the latest list
            RefreshSaveableObjects();

            // Create save data structure
            SaveData saveData = new SaveData
            {
                version = SAVE_VERSION,
                saveDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                saveSlot = slot
            };

            // Collect data from all saveable objects
            CollectSaveData(saveData);

            // Serialize to JSON
            string json = JsonUtility.ToJson(saveData, true); // pretty print for debugging

            // Write to file
            string filePath = GetSaveFilePath(slot);
            File.WriteAllText(filePath, json);

            Debug.Log($"[SaveManager] Game saved to slot {slot}: {filePath}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] Failed to save game: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Collects save data from all ISaveable objects in the scene.
    /// </summary>
    void CollectSaveData(SaveData saveData)
    {
        // Collect data from each saveable object
        foreach (var saveable in saveableObjects)
        {
            try
            {
                string id = saveable.GetSaveID();
                object state = saveable.SaveState();

                // Route to appropriate handler based on ID prefix
                if (id.StartsWith("Player_"))
                {
                    HandlePlayerSave(id, state, saveData);
                }
                else if (id.StartsWith("Pickup_"))
                {
                    HandlePickupSave(id, state, saveData);
                }
                else if (id.StartsWith("Pickup_Pistol_"))
                {
                    // Pistol pickups also use PickupSaveData
                    HandlePickupSave(id, state, saveData);
                }
                else if (id.StartsWith("Zombie_"))
                {
                    HandleZombieSave(id, state, saveData);
                }
                else if (id.StartsWith("DayNight_"))
                {
                    HandleDayNightSave(id, state, saveData);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error saving {saveable.GetSaveID()}: {e.Message}");
            }
        }

        // Also include pickups that were collected but are now destroyed
        Debug.Log($"[SaveManager] CollectSaveData: collectedPickupIDs has {collectedPickupIDs.Count} items");
        foreach (string collectedID in collectedPickupIDs)
        {
            Debug.Log($"[SaveManager] Collected pickup ID: {collectedID}");
            if (collectedID.StartsWith("Pickup_"))
            {
                if (!saveData.worldData.collectedPickups.Contains(collectedID))
                {
                    saveData.worldData.collectedPickups.Add(collectedID);
                    Debug.Log($"[SaveManager] Including destroyed pickup in save: {collectedID}");
                }
            }
        }

        // Also include zombies that were killed but are now destroyed
        Debug.Log($"[SaveManager] CollectSaveData: deadZombies has {deadZombies.Count} items");
        foreach (var kvp in deadZombies)
        {
            string zombieID = kvp.Key;
            ZombieSaveData zombieData = kvp.Value;
            // Check if this zombie is already in the save data (from a live zombie)
            var existingZombie = saveData.worldData.zombies.Find(z => z.uniqueID == zombieID);
            if (existingZombie == null)
            {
                // Zombie was destroyed, add it as dead
                saveData.worldData.zombies.Add(zombieData);
                Debug.Log($"[SaveManager] Including destroyed dead zombie in save: {zombieID}");
            }
            else
            {
                // Update existing zombie data to mark it as dead
                existingZombie.isDead = true;
                Debug.Log($"[SaveManager] Updated existing zombie to dead in save: {zombieID}");
            }
        }
    }

    void HandlePlayerSave(string id, object state, SaveData saveData)
    {
        if (state is PlayerSaveData playerData)
        {
            saveData.playerData = playerData;
        }
    }

    void HandlePickupSave(string id, object state, SaveData saveData)
    {
        if (state is PickupSaveData pickupData && pickupData.isCollected)
        {
            if (!saveData.worldData.collectedPickups.Contains(id))
            {
                saveData.worldData.collectedPickups.Add(id);
            }
        }
    }

    void HandleZombieSave(string id, object state, SaveData saveData)
    {
        if (state is ZombieSaveData zombieData)
        {
            zombieData.uniqueID = id;
            
            // Check if this zombie is already in the save data (prevent duplicates)
            var existingZombie = saveData.worldData.zombies.Find(z => z.uniqueID == id);
            if (existingZombie == null)
            {
                // Zombie not in save data yet, add it
                saveData.worldData.zombies.Add(zombieData);
            }
            else
            {
                // Zombie already exists, update it with the latest state
                existingZombie.position = zombieData.position;
                existingZombie.rotation = zombieData.rotation;
                existingZombie.currentHealth = zombieData.currentHealth;
                existingZombie.isDead = zombieData.isDead;
                existingZombie.isAggro = zombieData.isAggro;
                Debug.Log($"[SaveManager] Updated existing zombie in save: {id}");
            }
        }
    }

    void HandleDayNightSave(string id, object state, SaveData saveData)
    {
        if (state is DayNightSaveData dayNightData)
        {
            saveData.worldData.dayNightTime = dayNightData.currentTime;
            saveData.worldData.dayNightPhase = (int)dayNightData.currentPhase;
        }
    }

    /// <summary>
    /// Loads game state from the specified slot.
    /// </summary>
    public bool LoadGame(int slot)
    {
        if (slot < 1 || slot > maxSaveSlots)
        {
            Debug.LogError($"[SaveManager] Invalid save slot: {slot}");
            return false;
        }

        string filePath = GetSaveFilePath(slot);

        if (!File.Exists(filePath))
        {
            Debug.LogWarning($"[SaveManager] Save file not found: {filePath}");
            return false;
        }

        try
        {
            // Clear collected pickups and dead zombies when loading (they'll be restored from save data)
            collectedPickupIDs.Clear();
            deadZombies.Clear();
            spawningZombieIDs.Clear(); // Clear spawning tracking on new load

            // Read and deserialize JSON
            string json = File.ReadAllText(filePath);
            SaveData saveData = JsonUtility.FromJson<SaveData>(json);

            // Validate version (for future compatibility)
            if (saveData.version != SAVE_VERSION)
            {
                Debug.LogWarning($"[SaveManager] Save file version mismatch. Expected {SAVE_VERSION}, got {saveData.version}");
                // Could implement version migration here
            }

            // Always reload the scene to ensure a clean state
            // This prevents issues where pickups were collected after saving but before loading
            SceneManager.LoadScene("GameplayScene");
            // Wait for scene to load before applying save data
            StartCoroutine(LoadAfterSceneLoad(saveData));

            Debug.Log($"[SaveManager] Game loaded from slot {slot}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] Failed to load game: {e.Message}");
            return false;
        }
    }

    System.Collections.IEnumerator LoadAfterSceneLoad(SaveData saveData)
    {
        // Wait for scene to fully load
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();

        // Ensure time scale is restored (in case we were paused when loading)
        Time.timeScale = 1f;

        // Ensure cursor is locked for gameplay
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        ApplySaveData(saveData);

        Debug.Log($"[SaveManager] LoadAfterSceneLoad: Applied save data, timeScale={Time.timeScale}");
    }

    /// <summary>
    /// Applies save data to all ISaveable objects in the scene.
    /// </summary>
    void ApplySaveData(SaveData saveData)
    {
        RefreshSaveableObjects();

        // First, handle dead zombies that might not be in the scene anymore
        // (zombies that were destroyed after dying)
        foreach (var zombieData in saveData.worldData.zombies)
        {
            if (zombieData.isDead)
            {
                // Find the zombie in the scene by ID
                bool found = false;
                foreach (var saveable in saveableObjects)
                {
                    if (saveable.GetSaveID() == zombieData.uniqueID)
                    {
                        found = true;
                        break;
                    }
                }

                // If zombie is dead but not found in scene, it was destroyed
                // Track it so it stays dead on future saves
                if (!found)
                {
                    deadZombies[zombieData.uniqueID] = zombieData;
                    Debug.Log($"[SaveManager] Tracked destroyed dead zombie: {zombieData.uniqueID}");
                }
            }
        }

        // NEW: Spawn any zombies that are in save data but not in the scene
        // This handles runtime-spawned zombies (like from F7 debug spawn)
        List<ZombieSaveData> zombiesToSpawn = new List<ZombieSaveData>();
        HashSet<string> processedZombieIDs = new HashSet<string>(); // Track IDs to prevent duplicates
        
        foreach (var zombieData in saveData.worldData.zombies)
        {
            // Skip dead zombies (they're handled above)
            if (zombieData.isDead)
                continue;

            // Skip if we've already processed this ID (prevent duplicates in save data)
            if (processedZombieIDs.Contains(zombieData.uniqueID))
            {
                Debug.LogWarning($"[SaveManager] Duplicate zombie ID found in save data: {zombieData.uniqueID}. Skipping duplicate.");
                continue;
            }
            processedZombieIDs.Add(zombieData.uniqueID);

            // Check if this zombie exists in the scene OR is already being spawned
            bool found = false;
            foreach (var saveable in saveableObjects)
            {
                if (saveable.GetSaveID() == zombieData.uniqueID)
                {
                    found = true;
                    break;
                }
            }

            // Also check if we're already spawning this zombie
            if (!found && spawningZombieIDs.Contains(zombieData.uniqueID))
            {
                found = true;
                Debug.LogWarning($"[SaveManager] Zombie {zombieData.uniqueID} is already being spawned. Skipping duplicate spawn.");
            }

            // If zombie doesn't exist in scene and isn't being spawned, we need to spawn it
            if (!found)
            {
                zombiesToSpawn.Add(zombieData);
                spawningZombieIDs.Add(zombieData.uniqueID); // Mark as spawning
            }
        }

        // Spawn missing zombies (do this BEFORE applying state to existing zombies)
        // We need to do this synchronously to prevent race conditions
        if (zombiesToSpawn.Count > 0)
        {
            if (zombiePrefab == null)
            {
                Debug.LogError("[SaveManager] Cannot re-spawn runtime zombies: zombiePrefab is not assigned! Assign it in the Inspector.");
            }
            else
            {
                // Spawn zombies synchronously to prevent duplicates
                SpawnMissingZombiesSync(zombiesToSpawn);
            }
        }

        // Refresh saveable objects after spawning to include newly spawned zombies
        RefreshSaveableObjects();

        // Apply player data
        foreach (var saveable in saveableObjects)
        {
            try
            {
                string id = saveable.GetSaveID();

                if (id.StartsWith("Player_"))
                {
                    saveable.LoadState(saveData.playerData);
                }
                else if (id.StartsWith("Pickup_"))
                {
                    // Check if this pickup was collected
                    bool isCollected = saveData.worldData.collectedPickups.Contains(id);
                    Debug.Log($"[SaveManager] Loading pickup {id}: isCollected={isCollected}");
                    var pickupData = new PickupSaveData { isCollected = isCollected };
                    saveable.LoadState(pickupData);

                    // Track it in our collected list if it was collected
                    if (isCollected)
                    {
                        collectedPickupIDs.Add(id);
                    }
                }
                else if (id.StartsWith("Pickup_Pistol_"))
                {
                    // Pistol pickups also use PickupSaveData
                    bool isCollected = saveData.worldData.collectedPickups.Contains(id);
                    Debug.Log($"[SaveManager] Loading pistol pickup {id}: isCollected={isCollected}");
                    var pickupData = new PickupSaveData { isCollected = isCollected };
                    saveable.LoadState(pickupData);

                    // Track it in our collected list if it was collected
                    if (isCollected)
                    {
                        collectedPickupIDs.Add(id);
                    }
                }
                else if (id.StartsWith("Zombie_"))
                {
                    // Find zombie data by ID
                    var zombieData = saveData.worldData.zombies.Find(z => z.uniqueID == id);
                    if (zombieData != null)
                    {
                        // Only load state if zombie is not dead (dead zombies are handled separately)
                        // Also, zombies we just spawned already have their state loaded
                        if (!zombieData.isDead)
                        {
                            saveable.LoadState(zombieData);
                        }

                        // Track dead zombies in our dictionary
                        if (zombieData.isDead)
                        {
                            deadZombies[id] = zombieData;
                        }
                    }
                }
                else if (id.StartsWith("DayNight_"))
                {
                    var dayNightData = new DayNightSaveData
                    {
                        currentTime = saveData.worldData.dayNightTime,
                        currentPhase = (DayNightCycle.Phase)saveData.worldData.dayNightPhase
                    };
                    saveable.LoadState(dayNightData);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Error loading {saveable.GetSaveID()}: {e.Message}");
            }
        }
    }

    /// <summary>
    /// Checks if a save file exists for the specified slot.
    /// </summary>
    public bool SaveExists(int slot)
    {
        string filePath = GetSaveFilePath(slot);
        return File.Exists(filePath);
    }

    /// <summary>
    /// Gets save file metadata without loading the full save.
    /// </summary>
    public SaveMetadata GetSaveMetadata(int slot)
    {
        string filePath = GetSaveFilePath(slot);
        if (!File.Exists(filePath))
            return null;

        try
        {
            string json = File.ReadAllText(filePath);
            SaveData saveData = JsonUtility.FromJson<SaveData>(json);

            return new SaveMetadata
            {
                slot = slot,
                saveDate = saveData.saveDate,
                playTime = saveData.playTime,
                playerHealth = saveData.playerData.currentHealth,
                playerMaxHealth = saveData.playerData.maxHealth
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Spawns zombies synchronously to prevent race conditions and duplicates.
    /// This handles runtime-spawned zombies (like from F7 debug spawn).
    /// </summary>
    void SpawnMissingZombiesSync(List<ZombieSaveData> zombiesToSpawn)
    {
        foreach (var zombieData in zombiesToSpawn)
        {
            // Double-check we're not spawning a duplicate
            bool alreadyExists = false;
            foreach (var saveable in saveableObjects)
            {
                if (saveable.GetSaveID() == zombieData.uniqueID)
                {
                    alreadyExists = true;
                    Debug.LogWarning($"[SaveManager] Zombie {zombieData.uniqueID} already exists in scene. Skipping spawn.");
                    break;
                }
            }
            
            if (alreadyExists)
                continue;

            // Spawn the zombie at its saved position
            GameObject spawnedZombie = Instantiate(zombiePrefab, zombieData.position, zombieData.rotation);
            
            // Get the ZombieSaveable component (Awake should have run by now)
            ZombieSaveable zombieSaveable = spawnedZombie.GetComponent<ZombieSaveable>();
            if (zombieSaveable != null)
            {
                // Set the unique ID to match save data BEFORE loading state
                // This ensures the save system can find it and apply the correct state
                // Note: This overwrites any ID that was auto-generated in Awake, which is what we want
                zombieSaveable.uniqueID = zombieData.uniqueID;
                
                // Load the saved state (health, position, etc.)
                zombieSaveable.LoadState(zombieData);
                
                Debug.Log($"[SaveManager] Spawned and restored runtime zombie: {zombieData.uniqueID} at {zombieData.position}");
            }
            else
            {
                Debug.LogError($"[SaveManager] Spawned zombie prefab doesn't have ZombieSaveable component! Cannot restore state. Make sure the zombie prefab has ZombieSaveable attached.");
                // Destroy the zombie if it can't be saved
                Destroy(spawnedZombie);
            }
        }
        
        Debug.Log($"[SaveManager] Finished spawning {zombiesToSpawn.Count} runtime zombies");
    }

    /// <summary>
    /// Spawns zombies that were in save data but don't exist in the scene (async version - kept for backwards compatibility).
    /// This handles runtime-spawned zombies (like from F7 debug spawn).
    /// </summary>
    System.Collections.IEnumerator SpawnMissingZombies(List<ZombieSaveData> zombiesToSpawn)
    {
        foreach (var zombieData in zombiesToSpawn)
        {
            // Double-check we're not spawning a duplicate (safety check)
            if (spawningZombieIDs.Contains(zombieData.uniqueID))
            {
                // Check if it already exists in scene now
                RefreshSaveableObjects();
                bool alreadyExists = false;
                foreach (var saveable in saveableObjects)
                {
                    if (saveable.GetSaveID() == zombieData.uniqueID)
                    {
                        alreadyExists = true;
                        Debug.LogWarning($"[SaveManager] Zombie {zombieData.uniqueID} already exists in scene. Skipping spawn.");
                        break;
                    }
                }
                
                if (alreadyExists)
                {
                    spawningZombieIDs.Remove(zombieData.uniqueID);
                    continue;
                }
            }

            // Spawn the zombie at its saved position
            GameObject spawnedZombie = Instantiate(zombiePrefab, zombieData.position, zombieData.rotation);
            
            // Wait a frame for the zombie to initialize (ZombieSaveable Awake needs to run)
            yield return null;
            
            // Get the ZombieSaveable component
            ZombieSaveable zombieSaveable = spawnedZombie.GetComponent<ZombieSaveable>();
            if (zombieSaveable != null)
            {
                // Set the unique ID to match save data BEFORE loading state
                // This ensures the save system can find it and apply the correct state
                // Note: This overwrites any ID that was auto-generated in Awake, which is what we want
                zombieSaveable.uniqueID = zombieData.uniqueID;
                
                // Load the saved state (health, position, etc.)
                zombieSaveable.LoadState(zombieData);
                
                // Remove from spawning set now that it's spawned
                spawningZombieIDs.Remove(zombieData.uniqueID);
                
                Debug.Log($"[SaveManager] Spawned and restored runtime zombie: {zombieData.uniqueID} at {zombieData.position}");
            }
            else
            {
                Debug.LogError($"[SaveManager] Spawned zombie prefab doesn't have ZombieSaveable component! Cannot restore state. Make sure the zombie prefab has ZombieSaveable attached.");
                // Destroy the zombie if it can't be saved
                Destroy(spawnedZombie);
                spawningZombieIDs.Remove(zombieData.uniqueID);
            }
        }
        
        // Clear the spawning set
        spawningZombieIDs.Clear();
        
        // Refresh saveable objects to include the newly spawned zombies
        RefreshSaveableObjects();
        Debug.Log($"[SaveManager] Finished spawning {zombiesToSpawn.Count} runtime zombies");
    }

    /// <summary>
    /// Deletes a save file.
    /// </summary>
    public bool DeleteSave(int slot)
    {
        string filePath = GetSaveFilePath(slot);
        if (!File.Exists(filePath))
            return false;

        try
        {
            File.Delete(filePath);
            Debug.Log($"[SaveManager] Deleted save slot {slot}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] Failed to delete save: {e.Message}");
            return false;
        }
    }
}

/// <summary>
/// Metadata about a save file (for UI display).
/// </summary>
[Serializable]
public class SaveMetadata
{
    public int slot;
    public string saveDate;
    public float playTime;
    public int playerHealth;
    public int playerMaxHealth;
}

/// <summary>
/// Save data structures for specific components.
/// </summary>
[Serializable]
public class PickupSaveData
{
    public bool isCollected;
}

[Serializable]
public class DayNightSaveData
{
    public float currentTime;
    public DayNightCycle.Phase currentPhase;
}


