using UnityEngine;

/// <summary>
/// Manages the death screen UI panel visibility and player input disabling.
/// </summary>
public class DeathScreenController : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("The death screen panel GameObject (should contain death UI elements)")]
    public GameObject deathPanel;

    [Header("Player References")]
    [Tooltip("The player GameObject to disable on death")]
    public GameObject playerObject;

    [Tooltip("Auto-find player if not assigned (searches for GameObject with tag 'Player')")]
    public bool autoFindPlayer = true;

    // Cached component references (to avoid expensive GetComponent calls)
    private FirstPersonController cachedController;
    private WeaponManager cachedWeaponManager;
    private HitscanGun cachedHitscanGun;
    private KnifeWeapon cachedKnifeWeapon;
    private PlayerNoiseEmitter cachedNoiseEmitter;
    
    // Cached weapon GameObjects (to deactivate them on death)
    private GameObject cachedKnifeGO;
    private GameObject cachedPistolGO;

    // Cached zombie references (to avoid expensive FindObjectsOfType calls)
    private ZombieAttack[] cachedZombieAttacks;
    private ZombieChase[] cachedZombieChases;
    private UnityEngine.AI.NavMeshAgent[] cachedNavAgents;
    private bool zombieReferencesCached = false;

    private void Start()
    {
        // Hide death screen initially
        if (deathPanel != null)
            deathPanel.SetActive(false);

        // Auto-find player if needed
        if (autoFindPlayer && playerObject == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                playerObject = player;
        }

        // Cache player component references immediately
        CachePlayerReferences();

        // Cache zombie references after a short delay (let scene finish initializing)
        Invoke(nameof(CacheZombieReferences), 0.1f);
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
    /// Caches zombie component references to avoid expensive FindObjectsOfType calls
    /// </summary>
    private void CacheZombieReferences()
    {
        cachedZombieAttacks = FindObjectsOfType<ZombieAttack>();
        cachedZombieChases = FindObjectsOfType<ZombieChase>();
        cachedNavAgents = FindObjectsOfType<UnityEngine.AI.NavMeshAgent>();
        zombieReferencesCached = true;
    }

    /// <summary>
    /// Shows the death screen and disables player input
    /// </summary>
    public void ShowDeathScreen()
    {
        // DISABLE WEAPONS FIRST (before showing UI) to prevent input from being processed
        // This prevents weapons from firing when clicking death screen buttons
        DisablePlayerInput();
        
        // Show death panel
        if (deathPanel != null)
            deathPanel.SetActive(true);

        // Unlock and show cursor so player can click buttons
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        
        // Stop zombies from attacking
        StopZombieAI();
    }

    /// <summary>
    /// Hides the death screen (called when restarting)
    /// </summary>
    public void HideDeathScreen()
    {
        if (deathPanel != null)
            deathPanel.SetActive(false);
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
    /// Stops all zombie AI from attacking the player (uses cached references for performance)
    /// </summary>
    private void StopZombieAI()
    {
        // If references aren't cached yet, cache them now (fallback)
        if (!zombieReferencesCached)
        {
            CacheZombieReferences();
        }

        // Use cached references instead of expensive FindObjectsOfType calls
        if (cachedZombieAttacks != null)
        {
            foreach (var attack in cachedZombieAttacks)
            {
                if (attack != null)
                    attack.enabled = false;
            }
        }

        if (cachedZombieChases != null)
        {
            foreach (var chase in cachedZombieChases)
            {
                if (chase != null)
                    chase.enabled = false;
            }
        }

        // Stop NavMesh agents
        if (cachedNavAgents != null)
        {
            foreach (var agent in cachedNavAgents)
            {
                if (agent != null && agent.isActiveAndEnabled)
                    agent.isStopped = true;
            }
        }
    }

    /// <summary>
    /// Re-enables player input (called when restarting, uses cached references)
    /// </summary>
    public void EnablePlayerInput()
    {
        // Use cached references
        if (cachedController != null)
        {
            cachedController.enabled = true;
            cachedController.cameraCanMove = true;
            cachedController.playerCanMove = true;

            // Lock cursor again for gameplay
            if (cachedController.lockCursor)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        if (cachedWeaponManager != null)
            cachedWeaponManager.enabled = true;

        if (cachedHitscanGun != null)
            cachedHitscanGun.enabled = true;

        if (cachedKnifeWeapon != null)
            cachedKnifeWeapon.enabled = true;

        if (cachedNoiseEmitter != null)
            cachedNoiseEmitter.enabled = true;
    }
}

