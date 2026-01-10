using UnityEngine;

public class Pickup_Pistol : MonoBehaviour
{
    [Header("Pickup")]
    public bool autoEquipOnPickup = true;

    [Header("Audio")]
    public AudioClip pickupClip;
    [Range(0f, 1f)] public float pickupVolume = 0.9f;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        var wm = other.GetComponentInChildren<WeaponManager>();
        if (wm == null) wm = other.GetComponentInParent<WeaponManager>();
        if (wm == null) return;

        // Give pistol (start empty, as intended)
        wm.AcquirePistol(autoEquipOnPickup, 0, 0);

        // Play pickup sound
        if (pickupClip != null)
        {
            AudioSource.PlayClipAtPoint(
                pickupClip,
                transform.position,
                pickupVolume
            );
        }

        // Notify saveable component if it exists
        var saveable = GetComponent<Pickup_PistolSaveable>();
        if (saveable != null)
        {
            saveable.MarkAsCollected();
        }

        Destroy(gameObject);
    }
}
