using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// PROPER loading screen solution using async scene loading.
/// This is the industry-standard approach that actually works.
/// </summary>
public class AsyncSceneLoader : MonoBehaviour
{
    [Header("Loading Screen UI")]
    public GameObject loadingScreenPanel;
    public Text loadingText;
    public Image progressBar; // Optional progress bar
    public Image spinnerImage;
    public float spinnerRotationSpeed = 180f;

    [Header("Settings")]
    [Tooltip("Minimum time to show loading screen (prevents flash)")]
    public float minLoadTime = 0.5f;

    private Coroutine spinnerCoroutine;
    private static string sceneToLoad;

    /// <summary>
    /// Call this from your menu to load a scene with loading screen
    /// </summary>
    public static void LoadSceneWithLoadingScreen(string sceneName)
    {
        sceneToLoad = sceneName;
        SceneManager.LoadScene("LoadingScene"); // You'll need a dedicated loading scene
    }

    void Start()
    {
        if (!string.IsNullOrEmpty(sceneToLoad))
        {
            StartCoroutine(LoadSceneAsync(sceneToLoad));
        }
        else
        {
            // If no scene specified, just load the gameplay scene
            StartCoroutine(LoadSceneAsync("GameplayScene"));
        }

        // Start spinner
        if (spinnerImage != null)
            spinnerCoroutine = StartCoroutine(AnimateSpinner());
    }

    IEnumerator LoadSceneAsync(string sceneName)
    {
        float startTime = Time.realtimeSinceStartup;

        // Show loading screen
        if (loadingScreenPanel != null)
            loadingScreenPanel.SetActive(true);

        // Start async loading
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        
        // Don't activate the scene immediately - we control when it becomes active
        asyncLoad.allowSceneActivation = false;

        // Wait until scene is ready (90% loaded)
        while (asyncLoad.progress < 0.9f)
        {
            // Update progress bar if available
            if (progressBar != null)
                progressBar.fillAmount = asyncLoad.progress;

            // Update loading text
            if (loadingText != null)
                loadingText.text = $"Loading... {Mathf.RoundToInt(asyncLoad.progress * 100)}%";

            yield return null;
        }

        // Ensure minimum load time
        float elapsed = Time.realtimeSinceStartup - startTime;
        if (elapsed < minLoadTime)
            yield return new WaitForSecondsRealtime(minLoadTime - elapsed);

        // Now allow scene to activate
        asyncLoad.allowSceneActivation = true;

        // Wait for scene to fully activate
        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        // Stop spinner
        if (spinnerCoroutine != null)
        {
            StopCoroutine(spinnerCoroutine);
            spinnerCoroutine = null;
        }

        // Loading screen will be destroyed when scene loads
    }

    IEnumerator AnimateSpinner()
    {
        if (spinnerImage == null) yield break;

        while (true)
        {
            spinnerImage.transform.Rotate(0f, 0f, -spinnerRotationSpeed * Time.unscaledDeltaTime);
            yield return null;
        }
    }
}




