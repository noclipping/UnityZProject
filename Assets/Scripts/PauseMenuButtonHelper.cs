using UnityEngine;

/// <summary>
/// Helper script for pause menu buttons to call PauseMenuController and GameStateManager functions.
/// </summary>
public class PauseMenuButtonHelper : MonoBehaviour
{
    /// <summary>
    /// Called by Resume button - unpauses the game
    /// </summary>
    public void OnResumeButtonClicked()
    {
        var pauseController = FindObjectOfType<PauseMenuController>();
        if (pauseController != null)
        {
            pauseController.Unpause();
        }
        else
        {
            Debug.LogError("PauseMenuButtonHelper: PauseMenuController not found!");
        }
    }

    /// <summary>
    /// Called by Quit to Menu button - returns to main menu
    /// Note: We need to unpause first to restore time scale before loading the menu
    /// </summary>
    public void OnQuitToMenuButtonClicked()
    {
        // Unpause first to restore time scale
        var pauseController = FindObjectOfType<PauseMenuController>();
        if (pauseController != null)
        {
            pauseController.Unpause();
        }

        // Small delay to ensure time scale is restored before scene load
        // (Scene loading happens on next frame anyway, so this is safe)
        Time.timeScale = 1f;

        // Load main menu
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
            Debug.LogError("PauseMenuButtonHelper: GameStateManager not found!");
        }
    }
}


