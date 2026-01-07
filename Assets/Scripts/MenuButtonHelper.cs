using UnityEngine;

/// <summary>
/// Helper script for menu buttons to call GameStateManager functions.
/// Unity's event system can easily find these public void methods.
/// 
/// IMPORTANT: This should be on a separate GameObject from GameStateManager
/// to prevent it from being destroyed when the singleton pattern removes duplicate GameStateManagers.
/// </summary>
public class MenuButtonHelper : MonoBehaviour
{
    /// <summary>
    /// Called by Play button - loads the gameplay scene
    /// </summary>
    public void OnPlayButtonClicked()
    {
        Debug.Log("OnPlayButtonClicked called");
        
        // Try to use singleton instance first (this should exist if we came from gameplay)
        if (GameStateManager.Instance != null)
        {
            Debug.Log("Using GameStateManager.Instance to load gameplay scene");
            GameStateManager.Instance.LoadGameplayScene();
            return;
        }

        // Fallback: find it in the scene (or find the DontDestroyOnLoad one)
        var gsm = FindObjectOfType<GameStateManager>();
        if (gsm != null)
        {
            Debug.Log("Found GameStateManager via FindObjectOfType, loading gameplay scene");
            gsm.LoadGameplayScene();
        }
        else
        {
            Debug.LogError("MenuButtonHelper: GameStateManager not found! Make sure it exists in the scene.");
        }
    }

    /// <summary>
    /// Called by Quit button - quits the application
    /// </summary>
    public void OnQuitButtonClicked()
    {
        Debug.Log("OnQuitButtonClicked called");
        
        // QuitGame doesn't actually need GameStateManager, but we'll use it for consistency
        if (GameStateManager.Instance != null)
        {
            Debug.Log("Using GameStateManager.Instance to quit");
            GameStateManager.Instance.QuitGame();
            return;
        }

        var gsm = FindObjectOfType<GameStateManager>();
        if (gsm != null)
        {
            Debug.Log("Found GameStateManager via FindObjectOfType, quitting");
            gsm.QuitGame();
        }
        else
        {
            // Fallback: quit directly if GameStateManager not found
            Debug.LogWarning("MenuButtonHelper: GameStateManager not found, quitting directly");
            Application.Quit();
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #endif
        }
    }
}



