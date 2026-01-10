using UnityEngine;

/// <summary>
/// Component that makes a zombie saveable.
/// Attach this to any Zombie GameObject to track its state (health, position, alive/dead).
/// </summary>
[RequireComponent(typeof(Health))]
public class ZombieSaveable : MonoBehaviour, ISaveable
{
    [Header("Save Settings")]
    [Tooltip("Unique ID for this zombie. Leave empty to auto-generate from GameObject name.")]
    public string uniqueID = "";

    private Health zombieHealth;
    private ZombieDetection zombieDetection;

    void Awake()
    {
        zombieHealth = GetComponent<Health>();
        zombieDetection = GetComponent<ZombieDetection>();

        // Auto-generate ID if not set
        // Use scene hierarchy path for stable ID across scene loads
        // Note: If uniqueID is already set (e.g., by DebugCheats for runtime-spawned zombies),
        // we keep it as-is to preserve the stable ID
        if (string.IsNullOrEmpty(uniqueID))
        {
            // Get full path in scene hierarchy (e.g., "Parent/Child")
            string path = GetHierarchyPath(transform);
            // Use a hash of the path for a shorter, stable ID
            int pathHash = path.GetHashCode();
            uniqueID = $"Zombie_{gameObject.name}_{pathHash}";
        }
    }

    /// <summary>
    /// Gets the full hierarchy path of this GameObject (e.g., "Parent/Child/Grandchild")
    /// </summary>
    string GetHierarchyPath(Transform t)
    {
        if (t.parent == null)
            return t.name;
        return GetHierarchyPath(t.parent) + "/" + t.name;
    }

    public string GetSaveID()
    {
        return uniqueID;
    }

    void Start()
    {
        // Subscribe to death event if Health component has one, or check on Update
        // For now, we'll check in SaveState and notify SaveManager if dead
    }

    void OnDestroy()
    {
        // If zombie is being destroyed and was dead, make sure SaveManager knows
        if (zombieHealth != null && zombieHealth.IsDead && SaveManager.Instance != null)
        {
            var zombieData = new ZombieSaveData
            {
                uniqueID = uniqueID,
                position = transform.position,
                rotation = transform.rotation,
                currentHealth = 0,
                isDead = true,
                isAggro = false
            };
            SaveManager.Instance.MarkZombieDead(uniqueID, zombieData);
        }
    }

    public object SaveState()
    {
        if (zombieHealth == null)
            return null;

        var zombieData = new ZombieSaveData
        {
            uniqueID = uniqueID,
            position = transform.position,
            rotation = transform.rotation,
            currentHealth = (int)zombieHealth.currentHealth,
            isDead = zombieHealth.IsDead,
            isAggro = zombieDetection != null ? zombieDetection.IsAggro : false
        };

        // If zombie is dead, notify SaveManager BEFORE it gets destroyed
        // This ensures dead zombies are tracked even after destruction
        if (zombieHealth.IsDead && SaveManager.Instance != null)
        {
            SaveManager.Instance.MarkZombieDead(uniqueID, zombieData);
        }

        return zombieData;
    }

    public void LoadState(object state)
    {
        if (!(state is ZombieSaveData saveData) || zombieHealth == null)
            return;

        Debug.Log($"[ZombieSaveable] LoadState for {uniqueID}: isDead={saveData.isDead}, health={saveData.currentHealth}");

        // If zombie was dead, destroy it
        if (saveData.isDead)
        {
            Debug.Log($"[ZombieSaveable] Destroying dead zombie: {uniqueID}");
            Destroy(gameObject);
            return;
        }

        // Restore zombie state
        zombieHealth.currentHealth = saveData.currentHealth;
        zombieHealth.maxHealth = Mathf.Max(zombieHealth.maxHealth, saveData.currentHealth); // Ensure maxHealth is at least currentHealth

        // Restore position and rotation
        transform.position = saveData.position;
        transform.rotation = saveData.rotation;

        // Restore aggro state if needed
        if (zombieDetection != null)
        {
            // Note: We can't directly set IsAggro, but the detection system will handle it naturally
            // If you need to restore aggro state, you'd need to add a public method to ZombieDetection
        }

        Debug.Log($"[ZombieSaveable] Restored zombie {uniqueID}: health={zombieHealth.currentHealth}/{zombieHealth.maxHealth}");
    }
}

