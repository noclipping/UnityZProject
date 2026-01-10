using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Helper script for UI buttons to trigger save/load operations.
/// Attach this to buttons and wire up the OnClick events.
/// </summary>
public class SaveLoadButtonHelper : MonoBehaviour
{
    void Start()
    {
        // Verify button is wired up and auto-wire if needed
        Button button = GetComponent<Button>();
        if (button == null)
        {
            Debug.LogError($"[SaveLoadButtonHelper] No Button component found on {gameObject.name}!");
            return;
        }

        Debug.Log($"[SaveLoadButtonHelper] Button found on {gameObject.name}, action={action}, slot={saveSlot}");
        
        // Always ensure OnButtonClicked is wired up (handles scene reloads)
        // Remove any existing listeners first to avoid duplicates
        button.onClick.RemoveListener(OnButtonClicked);
        // Add our listener
        button.onClick.AddListener(OnButtonClicked);
        Debug.Log($"[SaveLoadButtonHelper] Auto-wired button {gameObject.name} to OnButtonClicked (runtime listener)");
        
        // Note: Inspector-wired listeners may show as "Missing" after scene reload,
        // but the runtime listener added here will work correctly
    }
    [Header("Save Slot")]
    [Tooltip("Which save slot this button operates on (1-3)")]
    public int saveSlot = 1;

    [Header("Button Type")]
    [Tooltip("What action this button performs")]
    public ButtonAction action = ButtonAction.Save;

    public enum ButtonAction
    {
        Save,
        Load,
        Delete
    }

    /// <summary>
    /// Called by UI button OnClick event.
    /// </summary>
    public void OnButtonClicked()
    {
        Debug.Log($"[SaveLoadButtonHelper] OnButtonClicked called: action={action}, slot={saveSlot}");
        
        if (SaveManager.Instance == null)
        {
            Debug.LogError("[SaveLoadButtonHelper] SaveManager.Instance is NULL! Make sure SaveManager exists and persists across scenes.");
            return;
        }

        Debug.Log($"[SaveLoadButtonHelper] SaveManager.Instance found: {SaveManager.Instance.gameObject.name}");

        switch (action)
        {
            case ButtonAction.Save:
                bool saveResult = SaveManager.Instance.SaveGame(saveSlot);
                Debug.Log($"[SaveLoadButtonHelper] Save button clicked for slot {saveSlot}, result: {saveResult}");
                break;

            case ButtonAction.Load:
                bool loadResult = SaveManager.Instance.LoadGame(saveSlot);
                Debug.Log($"[SaveLoadButtonHelper] Load button clicked for slot {saveSlot}, result: {loadResult}");
                break;

            case ButtonAction.Delete:
                bool deleteResult = SaveManager.Instance.DeleteSave(saveSlot);
                Debug.Log($"[SaveLoadButtonHelper] Delete button clicked for slot {saveSlot}, result: {deleteResult}");
                break;
        }
    }
}


