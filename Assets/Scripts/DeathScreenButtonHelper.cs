using UnityEngine;

/// <summary>
/// Helper script for death screen buttons to call GameStateManager functions.
/// </summary>
public class DeathScreenButtonHelper : MonoBehaviour
{
    /// <summary>
    /// Called by Restart button - reloads the current gameplay scene
    /// Uses the same approach as SceneReloader for consistency
    /// </summary>
    public void OnRestartButtonClicked()
    {
        // Just reload the scene - no need to re-enable anything first
        // The scene reload will reset everything automatically
        UnityEngine.SceneManagement.Scene currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        UnityEngine.SceneManagement.SceneManager.LoadScene(currentScene.buildIndex);
    }

    /// <summary>
    /// Called by Quit to Menu button - returns to main menu
    /// </summary>
    public void OnQuitToMenuButtonClicked()
    {
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.QuitToMenu();
            return;
        }

        var gsm = FindObjectOfType<GameStateManager>();
        if (gsm != null)
        {
            gsm.QuitToMenu();
        }
        else
        {
            Debug.LogError("DeathScreenButtonHelper: GameStateManager not found!");
        }
    }
}

