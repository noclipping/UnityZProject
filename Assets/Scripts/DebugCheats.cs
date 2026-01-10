using UnityEngine;

/// <summary>
/// Simple developer hotkeys. Can be toggled on/off at runtime.
/// Drop on a WorldSystems object and wire references in Inspector.
/// </summary>
public class DebugCheats : MonoBehaviour
{
    [Header("Enable")]
    public bool cheatsEnabled = true;
    public KeyCode toggleCheatsKey = KeyCode.F1;

    [Header("References (optional but recommended)")]
    public DayNightCycle dayNight;
    public PlayerHealth playerHealth;
    public WeaponManager weaponManager;

    [Tooltip("Assign your pistol gun if you want direct ammo injection. If null, we�ll try to auto-find.")]
    public HitscanGun pistolGun;

    [Header("Scene")]
    public SceneReloader sceneReloader;
    public KeyCode reloadSceneKey = KeyCode.B;

    [Header("Time Controls")]
    public KeyCode forceDayKey = KeyCode.F5;
    public KeyCode forceNightKey = KeyCode.F6;

    [Header("Ammo Cheats")]
    public KeyCode giveAmmoKey = KeyCode.F2;
    public int giveAmmoAmount = 30;

    public KeyCode refillMagKey = KeyCode.F3;

    [Header("Health Cheats")]
    public KeyCode healKey = KeyCode.F4;
    public int healAmount = 25;

    public KeyCode fullHealKey = KeyCode.F9;

    [Header("Spawn Zombie")]
    public KeyCode spawnZombieKey = KeyCode.F7;
    public GameObject zombiePrefab;

    [Tooltip("Max distance to raycast for spawn point.")]
    public float spawnMaxDistance = 100f;

    [Tooltip("How far above the hit point to spawn (prevents clipping into ground).")]
    public float spawnHeightOffset = 0.1f;

    [Tooltip("If true, we try to raycast down to find ground under the spawn point.")]
    public bool snapToGround = true;

    [Tooltip("Layer mask used for finding a spawn surface. Set this to your Ground layer if possible.")]
    public LayerMask spawnMask = ~0;

    [Header("Utility")]
    public bool logActions = true;

    // Counter for generating unique IDs for runtime-spawned zombies
    private static int runtimeZombieCounter = 0;

    void Awake()
    {
        // Auto-find common refs if not assigned
        if (dayNight == null) dayNight = FindObjectOfType<DayNightCycle>();
        if (playerHealth == null) playerHealth = FindObjectOfType<PlayerHealth>();
        if (weaponManager == null) weaponManager = FindObjectOfType<WeaponManager>();
        if (sceneReloader == null) sceneReloader = FindObjectOfType<SceneReloader>();

        if (pistolGun == null)
            pistolGun = FindObjectOfType<HitscanGun>();
    }

    void Update()
    {
        // Toggle cheats
        if (Input.GetKeyDown(toggleCheatsKey))
        {
            cheatsEnabled = !cheatsEnabled;
            if (logActions) Debug.Log($"[DebugCheats] cheatsEnabled = {cheatsEnabled}");
        }


        if (!cheatsEnabled) return;

        // Day / Night
        if (Input.GetKeyDown(forceDayKey))
        {
            if (dayNight != null)
            {
                dayNight.ForceDay();
                if (logActions) Debug.Log("[DebugCheats] Forced Day");
            }
            else if (logActions) Debug.LogWarning("[DebugCheats] No DayNightCycle reference.");
        }

        if (Input.GetKeyDown(forceNightKey))
        {
            if (dayNight != null)
            {
                dayNight.ForceNight();
                if (logActions) Debug.Log("[DebugCheats] Forced Night");
            }
            else if (logActions) Debug.LogWarning("[DebugCheats] No DayNightCycle reference.");
        }

        // Ammo
        if (Input.GetKeyDown(giveAmmoKey))
        {
            EnsurePistolGun();

            if (weaponManager != null && weaponManager.HasPistol())
            {
                // Preferred route: WeaponManager adds reserve ammo (keeps logic consistent)
                weaponManager.AddPistolReserveAmmo(giveAmmoAmount);
                if (logActions) Debug.Log($"[DebugCheats] +{giveAmmoAmount} pistol reserve ammo");
            }
            else if (pistolGun != null)
            {
                // Fallback if no WeaponManager
                pistolGun.AddReserveAmmo(giveAmmoAmount);
                if (logActions) Debug.Log($"[DebugCheats] +{giveAmmoAmount} pistol reserve ammo (direct)");
            }
            else if (logActions)
            {
                Debug.LogWarning("[DebugCheats] No pistol gun found to add ammo.");
            }
        }

        if (Input.GetKeyDown(refillMagKey))
        {
            EnsurePistolGun();

            if (pistolGun != null)
            {
                pistolGun.bulletsInMag = pistolGun.magSize;
                pistolGun.ShowAmmoUI(true);
                if (logActions) Debug.Log("[DebugCheats] Refilled mag to full");
            }
            else if (logActions)
            {
                Debug.LogWarning("[DebugCheats] No pistol gun found to refill mag.");
            }
        }

        // Health
        if (Input.GetKeyDown(healKey))
        {
            if (playerHealth != null)
            {
                // Assumes PlayerHealth has Heal(int)
                playerHealth.Heal(healAmount);
                if (logActions) Debug.Log($"[DebugCheats] Healed +{healAmount}");
            }
            else if (logActions)
            {
                Debug.LogWarning("[DebugCheats] No PlayerHealth reference.");
            }
        }

        if (Input.GetKeyDown(fullHealKey))
        {
            if (playerHealth != null)
            {
                playerHealth.Heal(999999);
                if (logActions) Debug.Log("[DebugCheats] Full heal");
            }
            else if (logActions)
            {
                Debug.LogWarning("[DebugCheats] No PlayerHealth reference.");
            }
        }

        // Spawn Zombie
        if (Input.GetKeyDown(spawnZombieKey))
        {
            SpawnZombieWhereLooking();
        }
    }

    void EnsurePistolGun()
    {
        if (pistolGun != null) return;

        // Try active scene first
        pistolGun = FindObjectOfType<HitscanGun>();
        if (pistolGun != null) return;

        // Try including inactive
        var guns = Resources.FindObjectsOfTypeAll<HitscanGun>();
        if (guns != null && guns.Length > 0)
            pistolGun = guns[0];
    }

    void SpawnZombieWhereLooking()
    {
        if (zombiePrefab == null)
        {
            if (logActions) Debug.LogWarning("[DebugCheats] No zombiePrefab assigned.");
            return;
        }

        Transform camT = null;

        // Prefer the gun's assigned camera transform (if present)
        if (pistolGun != null && pistolGun.cameraTransform != null)
            camT = pistolGun.cameraTransform;

        // Otherwise use Camera.main
        if (camT == null && Camera.main != null)
            camT = Camera.main.transform;

        if (camT == null)
        {
            if (logActions) Debug.LogWarning("[DebugCheats] No camera found to raycast from.");
            return;
        }

        Vector3 origin = camT.position;
        Vector3 dir = camT.forward;

        Vector3 spawnPos;
        Quaternion spawnRot;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, spawnMaxDistance, spawnMask, QueryTriggerInteraction.Ignore))
        {
            spawnPos = hit.point + hit.normal * spawnHeightOffset;

            // Face roughly toward the player (opposite of camera forward, flattened)
            Vector3 flatForward = camT.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
            spawnRot = Quaternion.LookRotation(-flatForward.normalized, Vector3.up);

            // Optional: snap to ground directly beneath the selected point
            if (snapToGround)
            {
                Vector3 downOrigin = spawnPos + Vector3.up * 2f;
                if (Physics.Raycast(downOrigin, Vector3.down, out RaycastHit groundHit, 10f, spawnMask, QueryTriggerInteraction.Ignore))
                {
                    spawnPos = groundHit.point + Vector3.up * spawnHeightOffset;
                }
            }
        }
        else
        {
            // If we didn't hit anything, spawn in front of the camera
            spawnPos = origin + dir * 10f;

            Vector3 flat = dir;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.001f) flat = Vector3.forward;
            spawnRot = Quaternion.LookRotation(-flat.normalized, Vector3.up);
        }

        GameObject spawnedZombie = Instantiate(zombiePrefab, spawnPos, spawnRot);

        // Ensure runtime-spawned zombies get stable IDs for save/load system
        // This allows them to be properly saved and restored
        ZombieSaveable zombieSaveable = spawnedZombie.GetComponent<ZombieSaveable>();
        if (zombieSaveable != null)
        {
            // Generate a stable, unique ID for runtime-spawned zombies
            // Using a counter ensures each zombie gets a unique ID that persists across saves
            runtimeZombieCounter++;
            string stableID = $"Zombie_Runtime_{runtimeZombieCounter}_{System.DateTime.Now.Ticks}";
            zombieSaveable.uniqueID = stableID;
            
            if (logActions) Debug.Log($"[DebugCheats] Spawned zombie at {spawnPos} with ID: {stableID}");
        }
        else
        {
            if (logActions) Debug.LogWarning($"[DebugCheats] Spawned zombie at {spawnPos} but it doesn't have ZombieSaveable component! It won't be saved. Make sure the zombie prefab has ZombieSaveable attached.");
        }
    }
}
