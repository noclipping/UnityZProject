using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles scene loading screen and pre-warms all expensive operations.
/// Shows a loading screen while initializing shaders, particles, UI, etc.
/// </summary>
public class SceneLoader : MonoBehaviour
{
    [Header("Enable Loading Screen")]
    [Tooltip("If false, pre-warming happens silently in background without loading screen")]
    public bool useLoadingScreen = false;

    [Header("Loading Screen UI (Only used if useLoadingScreen is true)")]
    [Tooltip("The loading screen panel (should be full-screen, initially active)")]
    public GameObject loadingScreenPanel;

    [Tooltip("Optional: Text component showing 'Loading...' or similar")]
    [SerializeField] private Text loadingText;

    [Tooltip("Optional: Image component for spinner animation")]
    [SerializeField] private Image spinnerImage;

    [Header("Pre-warming Settings")]
    [Tooltip("Pre-warm death screen UI (initializes shaders/materials) - This actually helps!")]
    public bool prewarmDeathScreen = true;

    [Tooltip("Pre-warm all particle systems in scene - This actually helps!")]
    public bool prewarmParticles = true;

    [Tooltip("Pre-warm all UI elements (activates them briefly)")]
    public bool prewarmUI = true;

    [Tooltip("Additional frames to wait for Unity initialization")]
    public int initializationFrames = 3;

    private Coroutine spinnerCoroutine;
    private GameObject playerObject;
    private FirstPersonController cachedController;
    private WeaponManager cachedWeaponManager;

    void Start()
    {
        // Cache player references early
        CachePlayerReferences();

        // Start loading process
        StartCoroutine(LoadingSequence());
    }

    void CachePlayerReferences()
    {
        playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            cachedController = playerObject.GetComponent<FirstPersonController>();
            cachedWeaponManager = playerObject.GetComponent<WeaponManager>();
        }
    }

    IEnumerator LoadingSequence()
    {
        if (useLoadingScreen)
        {
            // PAUSE THE GAME - prevents all gameplay during loading
            Time.timeScale = 0f;

            // Disable player input immediately
            DisablePlayerInput();

            // Show loading screen
            if (loadingScreenPanel != null)
                loadingScreenPanel.SetActive(true);

            // Start spinner animation if available (uses unscaledDeltaTime so works while paused)
            if (spinnerImage != null)
                spinnerCoroutine = StartCoroutine(AnimateSpinner());
        }

        // Pre-warm everything (silently in background if no loading screen)
        yield return StartCoroutine(PreWarmEverything());

        if (useLoadingScreen)
        {
            // Stop spinner
            if (spinnerCoroutine != null)
            {
                StopCoroutine(spinnerCoroutine);
                spinnerCoroutine = null;
            }

            // UNPAUSE THE GAME
            Time.timeScale = 1f;

            // Re-enable player input
            EnablePlayerInput();

            // Hide loading screen
            if (loadingScreenPanel != null)
                loadingScreenPanel.SetActive(false);
        }
    }

    IEnumerator PreWarmEverything()
    {
        // 1. Pre-warm death screen UI
        if (prewarmDeathScreen)
        {
            yield return StartCoroutine(PreWarmDeathScreen());
        }

        // 2. Pre-warm particle systems
        if (prewarmParticles)
        {
            yield return StartCoroutine(PreWarmParticleSystems());
        }

        // 3. Pre-warm UI elements
        if (prewarmUI)
        {
            yield return StartCoroutine(PreWarmUIElements());
        }

        // 4. Pre-warm custom IPreWarmable objects
        yield return StartCoroutine(PreWarmCustomObjects());

        // 5. Force a few frames for Unity to finish initializing
        for (int i = 0; i < initializationFrames; i++)
        {
            yield return null;
        }
    }

    IEnumerator PreWarmDeathScreen()
    {
        var deathScreen = FindObjectOfType<DeathScreenController>();
        if (deathScreen != null && deathScreen.deathPanel != null)
        {
            // Activate briefly to initialize shaders/materials
            bool wasActive = deathScreen.deathPanel.activeSelf;
            deathScreen.deathPanel.SetActive(true);

            // Wait a frame for initialization
            yield return null;

            // Deactivate if it wasn't active before
            if (!wasActive)
                deathScreen.deathPanel.SetActive(false);
        }
    }

    IEnumerator PreWarmParticleSystems()
    {
        // Find all particle systems in the scene
        ParticleSystem[] particles = FindObjectsOfType<ParticleSystem>(true); // include inactive

        foreach (var ps in particles)
        {
            if (ps != null)
            {
                // Simulate a tiny amount to initialize the system
                ps.Simulate(0.01f, true, true, true);
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        // Wait a frame after pre-warming all particles
        yield return null;
    }

    IEnumerator PreWarmUIElements()
    {
        // Find all Canvas groups and UI elements
        Canvas[] canvases = FindObjectsOfType<Canvas>(true);

        foreach (var canvas in canvases)
        {
            if (canvas != null && canvas.gameObject.activeInHierarchy)
            {
                // Force canvas to update (initializes renderers)
                canvas.enabled = false;
                yield return null;
                canvas.enabled = true;
                yield return null;
            }
        }
    }

    IEnumerator PreWarmCustomObjects()
    {
        // Find all objects that implement IPreWarmable
        MonoBehaviour[] allMonoBehaviours = FindObjectsOfType<MonoBehaviour>(true);
        List<IPreWarmable> preWarmables = new List<IPreWarmable>();

        foreach (var mb in allMonoBehaviours)
        {
            if (mb is IPreWarmable preWarmable)
            {
                preWarmables.Add(preWarmable);
            }
        }

        // Pre-warm each custom object
        foreach (var preWarmable in preWarmables)
        {
            if (preWarmable != null)
            {
                yield return preWarmable.PreWarm();
            }
        }
    }


    void DisablePlayerInput()
    {
        if (playerObject == null) return;

        if (cachedController != null)
        {
            cachedController.enabled = false;
            cachedController.cameraCanMove = false;
            cachedController.playerCanMove = false;
        }

        if (cachedWeaponManager != null)
            cachedWeaponManager.enabled = false;
    }

    void EnablePlayerInput()
    {
        if (playerObject == null) return;

        if (cachedController != null)
        {
            cachedController.enabled = true;
            cachedController.cameraCanMove = true;
            cachedController.playerCanMove = true;
        }

        if (cachedWeaponManager != null)
            cachedWeaponManager.enabled = true;
    }

    IEnumerator AnimateSpinner()
    {
        if (spinnerImage == null) yield break;

        const float rotationSpeed = 180f; // degrees per second

        while (true)
        {
            // Rotate spinner (using unscaled time since game is paused)
            spinnerImage.transform.Rotate(0f, 0f, -rotationSpeed * Time.unscaledDeltaTime);
            yield return null;
        }
    }
}

