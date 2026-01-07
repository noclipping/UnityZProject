using UnityEngine;

/// <summary>
/// Manages the pause menu UI panel visibility, game pausing, and player input disabling.
/// Handles Escape key to toggle pause state.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("The pause menu panel GameObject (should contain pause UI elements)")]
    public GameObject pausePanel;

    [Header("Player References")]
    [Tooltip("The player GameObject to disable on pause")]
    public GameObject playerObject;

    [Tooltip("Auto-find player if not assigned (searches for GameObject with tag 'Player')")]
    public bool autoFindPlayer = true;

    [Header("Input")]
    [Tooltip("Key to toggle pause menu (default: Escape)")]
    public KeyCode pauseKey = KeyCode.Escape;

    // Cached component references (to avoid expensive GetComponent calls)
    private FirstPersonController cachedController;
    private WeaponManager cachedWeaponManager;
    private HitscanGun cachedHitscanGun;
    private KnifeWeapon cachedKnifeWeapon;
    private PlayerNoiseEmitter cachedNoiseEmitter;
    
    // Cached weapon GameObjects (to deactivate them on pause)
    private GameObject cachedKnifeGO;
    private GameObject cachedPistolGO;

    // Pause state
    private bool isPaused = false;
    
    // Track which weapon was equipped before pausing (so we can restore it)
    private bool wasPistolEquipped = false;

    private void Start()
    {
        // Hide pause menu initially
        if (pausePanel != null)
            pausePanel.SetActive(false);

        // Auto-find player if needed
        if (autoFindPlayer && playerObject == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                playerObject = player;
        }

        // Cache player component references immediately
        CachePlayerReferences();
    }

    void Update()
    {
        // Check for pause key press
        if (Input.GetKeyDown(pauseKey))
        {
            TogglePause();
        }
    }

    /// <summary>
    /// Caches player component references to avoid expensive GetComponent calls
    /// </summary>
    private void CachePlayerReferences()
    {
        if (playerObject == null) return;

        cachedController = playerObject.GetComponent<FirstPersonController>();
        cachedWeaponManager = playerObject.GetComponent<WeaponManager>();
        cachedHitscanGun = playerObject.GetComponentInChildren<HitscanGun>();
        cachedKnifeWeapon = playerObject.GetComponentInChildren<KnifeWeapon>();
        cachedNoiseEmitter = playerObject.GetComponent<PlayerNoiseEmitter>();
        
        // Cache weapon GameObjects from WeaponManager (these are public fields)
        if (cachedWeaponManager != null)
        {
            cachedKnifeGO = cachedWeaponManager.knifeGO;
            cachedPistolGO = cachedWeaponManager.pistolGO;
        }
    }

    /// <summary>
    /// Toggles pause state (pauses if unpaused, unpauses if paused)
    /// </summary>
    public void TogglePause()
    {
        if (isPaused)
        {
            Unpause();
        }
        else
        {
            Pause();
        }
    }

    /// <summary>
    /// Pauses the game - freezes time, shows pause menu, disables player input
    /// </summary>
    public void Pause()
    {
        if (isPaused) return; // Already paused

        isPaused = true;

        // Track which weapon was equipped before pausing
        if (cachedWeaponManager != null)
        {
            wasPistolEquipped = cachedWeaponManager.IsPistolEquipped();
        }

        // Freeze time (this automatically freezes zombies, animations, etc.)
        Time.timeScale = 0f;

        // Show pause panel
        if (pausePanel != null)
            pausePanel.SetActive(true);

        // Unlock and show cursor so player can click buttons
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Disable player input
        DisablePlayerInput();
    }

    /// <summary>
    /// Unpauses the game - resumes time, hides pause menu, enables player input
    /// </summary>
    public void Unpause()
    {
        if (!isPaused) return; // Already unpaused

        isPaused = false;

        // Resume time
        Time.timeScale = 1f;

        // Hide pause panel
        if (pausePanel != null)
            pausePanel.SetActive(false);

        // Lock cursor again for gameplay
        if (cachedController != null && cachedController.lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // Re-enable player input
        EnablePlayerInput();
    }

    /// <summary>
    /// Disables all player input components (uses cached references for performance)
    /// </summary>
    private void DisablePlayerInput()
    {
        // Use cached references instead of GetComponent calls
        if (cachedController != null)
        {
            cachedController.enabled = false;
            cachedController.cameraCanMove = false;
            cachedController.playerCanMove = false;
        }

        if (cachedWeaponManager != null)
            cachedWeaponManager.enabled = false;

        // Disable weapon components
        if (cachedHitscanGun != null)
            cachedHitscanGun.enabled = false;

        if (cachedKnifeWeapon != null)
            cachedKnifeWeapon.enabled = false;
        
        // Deactivate weapon GameObjects to ensure they can't fire
        // This is more reliable than just disabling components
        if (cachedKnifeGO != null)
            cachedKnifeGO.SetActive(false);
        if (cachedPistolGO != null)
            cachedPistolGO.SetActive(false);

        if (cachedNoiseEmitter != null)
            cachedNoiseEmitter.enabled = false;
    }

    /// <summary>
    /// Re-enables player input (uses cached references)
    /// </summary>
    private void EnablePlayerInput()
    {
        // Use cached references
        if (cachedController != null)
        {
            cachedController.enabled = true;
            cachedController.cameraCanMove = true;
            cachedController.playerCanMove = true;
        }

        if (cachedWeaponManager != null)
            cachedWeaponManager.enabled = true;

        if (cachedHitscanGun != null)
            cachedHitscanGun.enabled = true;

        if (cachedKnifeWeapon != null)
            cachedKnifeWeapon.enabled = true;
        
        // Restore the weapon that was equipped before pausing
        // This ensures the correct weapon is visible when resuming
        if (wasPistolEquipped)
        {
            // Pistol was equipped - activate pistol, deactivate knife
            if (cachedPistolGO != null)
                cachedPistolGO.SetActive(true);
            if (cachedKnifeGO != null)
                cachedKnifeGO.SetActive(false);
        }
        else
        {
            // Knife was equipped - activate knife, deactivate pistol
            if (cachedKnifeGO != null)
                cachedKnifeGO.SetActive(true);
            if (cachedPistolGO != null)
                cachedPistolGO.SetActive(false);
        }

        if (cachedNoiseEmitter != null)
            cachedNoiseEmitter.enabled = true;
    }

    /// <summary>
    /// Returns whether the game is currently paused
    /// </summary>
    public bool IsPaused()
    {
        return isPaused;
    }
}

