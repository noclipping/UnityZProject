using UnityEngine;

/// <summary>
/// Component that handles saving and loading player state.
/// Attach this to the Player GameObject.
/// </summary>
public class PlayerSaveable : MonoBehaviour, ISaveable
{
    private PlayerHealth playerHealth;
    private PlayerHunger playerHunger;
    private PlayerInventory playerInventory;
    private WeaponManager weaponManager;
    private FirstPersonController firstPersonController;

    void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        playerHunger = GetComponent<PlayerHunger>();
        playerInventory = GetComponent<PlayerInventory>();
        weaponManager = GetComponentInChildren<WeaponManager>();
        if (weaponManager == null)
            weaponManager = GetComponentInParent<WeaponManager>();
        firstPersonController = GetComponent<FirstPersonController>();
    }

    public string GetSaveID()
    {
        return "Player_Main";
    }

    public object SaveState()
    {
        var saveData = new PlayerSaveData
        {
            currentHealth = playerHealth != null ? playerHealth.currentHealth : 100,
            maxHealth = playerHealth != null ? playerHealth.maxHealth : 100,
            currentHunger = playerHunger != null ? playerHunger.hunger : 100f,
            maxHunger = playerHunger != null ? playerHunger.maxHunger : 100f,
            position = transform.position,
            rotation = transform.rotation,
            ammo = playerInventory != null ? playerInventory.pistolAmmo : 0,
            food = playerInventory != null ? playerInventory.foodCount : 0,
            bandages = playerInventory != null ? playerInventory.bandageCount : 0,
            hasPistol = weaponManager != null ? weaponManager.HasPistol() : false,
            pistolEquipped = weaponManager != null ? weaponManager.IsPistolEquipped() : false
        };

        // Get pistol ammo details if available
        if (weaponManager != null && weaponManager.HasPistol())
        {
            var pistolGun = weaponManager.GetComponentInChildren<HitscanGun>(true); // Include inactive
            if (pistolGun != null)
            {
                saveData.pistolMagazineAmmo = pistolGun.bulletsInMag;
                saveData.pistolReserveAmmo = pistolGun.reserveAmmo;
                Debug.Log($"[PlayerSaveable] Saving pistol ammo: mag={pistolGun.bulletsInMag}, reserve={pistolGun.reserveAmmo}");
            }
            else
            {
                Debug.LogWarning("[PlayerSaveable] Could not find HitscanGun component to save ammo!");
            }
        }

        return saveData;
    }

    public void LoadState(object state)
    {
        if (!(state is PlayerSaveData saveData))
            return;

        // Restore health
        if (playerHealth != null)
        {
            playerHealth.currentHealth = saveData.currentHealth;
            playerHealth.maxHealth = saveData.maxHealth;
            playerHealth.UpdateHealthUI(force: true);
        }

        // Restore hunger
        if (playerHunger != null)
        {
            playerHunger.hunger = saveData.currentHunger;
            playerHunger.maxHunger = saveData.maxHunger;
            playerHunger.UpdateUI(force: true);
        }

        // Restore inventory
        if (playerInventory != null)
        {
            playerInventory.pistolAmmo = saveData.ammo;
            playerInventory.foodCount = saveData.food;
            playerInventory.bandageCount = saveData.bandages;
            playerInventory.UpdateUI();
        }

        // Restore weapons
        if (weaponManager != null)
        {
            // Find HitscanGun component (include inactive GameObjects)
            HitscanGun pistolGun = null;
            if (weaponManager.pistolGO != null)
            {
                pistolGun = weaponManager.pistolGO.GetComponentInChildren<HitscanGun>(true);
            }
            if (pistolGun == null)
            {
                pistolGun = weaponManager.GetComponentInChildren<HitscanGun>(true);
            }

            if (saveData.hasPistol && !weaponManager.HasPistol())
            {
                // Acquire pistol if we don't have it
                weaponManager.AcquirePistol(autoEquip: false, startBulletsInMag: saveData.pistolMagazineAmmo, ignored: 0);
                
                // Re-find pistolGun after acquiring (in case it was null before)
                if (pistolGun == null)
                {
                    if (weaponManager.pistolGO != null)
                        pistolGun = weaponManager.pistolGO.GetComponentInChildren<HitscanGun>(true);
                    if (pistolGun == null)
                        pistolGun = weaponManager.GetComponentInChildren<HitscanGun>(true);
                }
                
                // Restore reserve ammo after acquiring (AcquirePistol sets it to inventory.pistolAmmo, so we override it)
                if (pistolGun != null)
                {
                    Debug.Log($"[PlayerSaveable] Before restore - mag={pistolGun.bulletsInMag}, reserve={pistolGun.reserveAmmo}, saved mag={saveData.pistolMagazineAmmo}, saved reserve={saveData.pistolReserveAmmo}");
                    pistolGun.reserveAmmo = saveData.pistolReserveAmmo;
                    pistolGun.bulletsInMag = saveData.pistolMagazineAmmo; // Also restore magazine ammo in case AcquirePistol changed it
                    pistolGun.UpdateAmmoUI();
                    Debug.Log($"[PlayerSaveable] After restore - mag={pistolGun.bulletsInMag}, reserve={pistolGun.reserveAmmo}");
                }
                else
                {
                    Debug.LogError("[PlayerSaveable] pistolGun is NULL after AcquirePistol! Cannot restore ammo.");
                }
            }
            else if (weaponManager.HasPistol())
            {
                // Restore ammo for existing pistol
                if (pistolGun != null)
                {
                    Debug.Log($"[PlayerSaveable] Before restore (existing pistol) - mag={pistolGun.bulletsInMag}, reserve={pistolGun.reserveAmmo}, saved mag={saveData.pistolMagazineAmmo}, saved reserve={saveData.pistolReserveAmmo}");
                    pistolGun.bulletsInMag = saveData.pistolMagazineAmmo;
                    pistolGun.reserveAmmo = saveData.pistolReserveAmmo;
                    pistolGun.UpdateAmmoUI();
                    Debug.Log($"[PlayerSaveable] After restore (existing pistol) - mag={pistolGun.bulletsInMag}, reserve={pistolGun.reserveAmmo}");
                }
                else
                {
                    Debug.LogWarning("[PlayerSaveable] Could not find HitscanGun component to restore ammo! Trying alternative search...");
                    // Try finding it directly from pistolGO
                    if (weaponManager.pistolGO != null)
                    {
                        pistolGun = weaponManager.pistolGO.GetComponentInChildren<HitscanGun>(true);
                        if (pistolGun != null)
                        {
                            Debug.Log("[PlayerSaveable] Found HitscanGun via alternative search!");
                            pistolGun.bulletsInMag = saveData.pistolMagazineAmmo;
                            pistolGun.reserveAmmo = saveData.pistolReserveAmmo;
                            pistolGun.UpdateAmmoUI();
                            Debug.Log($"[PlayerSaveable] Restored pistol ammo (alternative): mag={pistolGun.bulletsInMag}, reserve={pistolGun.reserveAmmo}");
                        }
                    }
                }
            }

            // Restore equipped weapon (do this after restoring ammo)
            if (saveData.pistolEquipped && weaponManager.HasPistol())
            {
                weaponManager.EquipPistol(force: true, animate: false);
            }
            else
            {
                weaponManager.EquipKnife(force: true, animate: false);
            }
        }

        // Restore position and rotation
        if (firstPersonController != null)
        {
            // Use character controller's transform
            transform.position = saveData.position;
            transform.rotation = saveData.rotation;
        }
        else
        {
            transform.position = saveData.position;
            transform.rotation = saveData.rotation;
        }
    }
}

