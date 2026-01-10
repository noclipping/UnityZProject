using UnityEngine;

public enum PickupType { Ammo, Food, Bandage }

public class Pickup : MonoBehaviour
{
    [Header("Pickup")]
    public PickupType type = PickupType.Ammo;
    public int amount = 10;

    [Header("Audio")]
    public AudioClip pickupClip;
    [Range(0f, 1f)] public float pickupVolume = 0.85f;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // --- APPLY EFFECT ---
        var inv = other.GetComponent<PlayerInventory>();

        switch (type)
        {
            case PickupType.Ammo:
                {
                    // Bank ammo if pistol not owned yet; otherwise add to pistol reserve.
                    var wm = other.GetComponentInChildren<WeaponManager>();
                    if (wm == null) wm = other.GetComponentInParent<WeaponManager>();

                    if (wm != null && wm.HasPistol())
                    {
                        wm.AddPistolReserveAmmo(amount);
                    }
                    else
                    {
                        if (inv != null)
                            inv.AddPistolAmmo(amount);
                    }
                    break;
                }

            case PickupType.Food:
                {
                    if (inv != null) inv.AddFood(amount);
                    break;
                }

            case PickupType.Bandage:
                {
                    if (inv != null) inv.AddBandage(amount);
                    break;
                }
        }

        // --- PLAY SOUND ---
        if (pickupClip != null)
        {
            AudioSource.PlayClipAtPoint(pickupClip, transform.position, pickupVolume);
        }

        // Notify saveable component if it exists
        var saveable = GetComponent<PickupSaveable>();
        if (saveable != null)
        {
            saveable.MarkAsCollected();
        }

        Destroy(gameObject);
    }

}
