using UnityEngine;

/// <summary>
/// Component that makes a pickup saveable.
/// Attach this to any Pickup GameObject to track if it's been collected.
/// </summary>
[RequireComponent(typeof(Pickup))]
public class PickupSaveable : MonoBehaviour, ISaveable
{
    [Header("Save Settings")]
    [Tooltip("Unique ID for this pickup. Leave empty to auto-generate from GameObject name.")]
    public string uniqueID = "";

    private Pickup pickup;
    private bool isCollected = false;

    void Awake()
    {
        pickup = GetComponent<Pickup>();

        // Auto-generate ID if not set
        // Use scene hierarchy path for stable ID across scene loads
        if (string.IsNullOrEmpty(uniqueID))
        {
            // Get full path in scene hierarchy (e.g., "Parent/Child")
            string path = GetHierarchyPath(transform);
            // Use a hash of the path for a shorter, stable ID
            int pathHash = path.GetHashCode();
            uniqueID = $"Pickup_{gameObject.name}_{pathHash}";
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

    void Start()
    {
        // Check if this pickup was already collected in a previous save
        if (SaveManager.Instance != null)
        {
            // This will be handled during load, but we can check here too
        }
    }

    public string GetSaveID()
    {
        return uniqueID;
    }

    public object SaveState()
    {
        return new PickupSaveData
        {
            isCollected = isCollected
        };
    }

    public void LoadState(object state)
    {
        if (state is PickupSaveData saveData)
        {
            Debug.Log($"[PickupSaveable] LoadState for {uniqueID}: isCollected={saveData.isCollected}");
            if (saveData.isCollected)
            {
                // This pickup was collected, destroy it
                Debug.Log($"[PickupSaveable] Destroying collected pickup: {uniqueID}");
                isCollected = true;
                Destroy(gameObject);
            }
            else
            {
                Debug.Log($"[PickupSaveable] Keeping uncollected pickup: {uniqueID}");
            }
        }
    }

    /// <summary>
    /// Call this when the pickup is collected.
    /// </summary>
    public void MarkAsCollected()
    {
        isCollected = true;
        
        // Notify SaveManager BEFORE destroying the GameObject
        // This ensures the pickup is tracked even after it's destroyed
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.MarkPickupCollected(uniqueID);
        }
    }
}


