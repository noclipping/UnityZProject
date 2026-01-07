using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton manager that handles game state transitions and scene loading.
/// Persists across scenes to maintain state.
/// </summary>
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    [Header("Scene Names")]
    [Tooltip("Name of the main menu scene (must match scene name in Build Settings)")]
    public string mainMenuSceneName = "MainMenuScene";

    [Tooltip("Name of the gameplay scene (must match scene name in Build Settings)")]
    public string gameplaySceneName = "GameplayScene";

    void Awake()
    {
        // Singleton pattern - only one instance should exist
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            // If another instance exists, destroy this one
            Destroy(gameObject);
            return;
        }
    }

    /// <summary>
    /// Loads the gameplay scene (starts the game)
    /// Uses async loading if AsyncSceneLoader is available, otherwise sync
    /// </summary>
    public void LoadGameplayScene()
    {
        // Check if we have async loading available
        var asyncLoader = FindObjectOfType<AsyncSceneLoader>();
        if (asyncLoader != null)
        {
            AsyncSceneLoader.LoadSceneWithLoadingScreen(gameplaySceneName);
        }
        else
        {
            // Fallback to synchronous loading
            SceneManager.LoadScene(gameplaySceneName);
        }
    }

    /// <summary>
    /// Restarts the current gameplay scene
    /// </summary>
    public void RestartGame()
    {
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.buildIndex);
    }

    /// <summary>
    /// Returns to the main menu scene
    /// </summary>
    public void QuitToMenu()
    {
        // Unlock cursor before loading menu (menu needs cursor for buttons)
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Restore time scale in case we're coming from pause menu
        Time.timeScale = 1f;

        SceneManager.LoadScene(mainMenuSceneName);
    }

    /// <summary>
    /// Quits the application (works in build, stops play mode in editor)
    /// </summary>
    public void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}

