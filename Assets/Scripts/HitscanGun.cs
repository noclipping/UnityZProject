using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class HitscanGun : MonoBehaviour
{
    [Header("References")]
    public Transform muzzle;
    public Animator gunAnimator;
    public AudioSource audioSource;

    [Tooltip("Usually your PlayerCamera transform. Spread + recoil uses this to aim.")]
    public Transform cameraTransform;

    [Header("UI (Optional)")]
    public Text ammoText; // legacy Text (not TMP)

    [Header("Audio")]
    public AudioClip fireClip;
    [Range(0f, 1f)] public float fireVolume = 0.9f;
    public AudioClip reloadClip;
    [Range(0f, 1f)] public float reloadVolume = 0.9f;
    public AudioClip emptyClickClip;
    [Range(0f, 1f)] public float emptyVolume = 0.9f;

    [Header("Muzzle Flash")]
    public GameObject muzzleFlashPrefab;
    public float muzzleFlashDestroy = 0.10f;
    public float muzzleFlashForwardOffset = 0.05f;

    [Header("Optional: Extra Flash/Light Prefab")]
    public GameObject muzzleLightPrefab;
    public float muzzleLightDestroy = 0.10f;
    public float muzzleLightForwardOffset = 0.05f;

    [Header("Impact VFX")]
    public GameObject impactConcretePrefab;
    public GameObject impactBloodPrefab;
    public float impactDestroy = 1.5f;
    public float impactOffset = 0.01f;

    [Header("Gun Tuning")]
    public float range = 100f;
    public float damage = 25f;
    public float fireRate = 10f;
    public bool automatic = false;

    [Header("Ammo")]
    public int magSize = 12;
    public int bulletsInMag = 12;
    public int reserveAmmo = 48;
    public float reloadTime = 1.1f;
    public bool autoReloadWhenEmpty = true;

    [Header("Input")]
    public KeyCode fireKey = KeyCode.Mouse0;
    public KeyCode reloadKey = KeyCode.R;

    [Header("Animation")]
    public string fireTrigger = "Fire";
    public string reloadTrigger = "Reload"; // optional if you have it

    // ---------------- RECOIL ----------------
    [Header("Recoil (Camera Kick)")]
    public float recoilUp = 1.8f;
    public float recoilSide = 0.6f;
    public float recoilSnappiness = 18f;
    public float recoilReturnSpeed = 22f;

    private Vector2 recoilCurrent;
    private Vector2 recoilTarget;

    // ---------------- SPREAD (Spam-only) ----------------
    [Header("Spread (Spam-only)")]
    public float maxSpread = 2.0f;
    public float spreadPerShot = 0.6f;
    public float spreadResetDelay = 0.18f;
    public float spreadRecoverSpeed = 10f;

    private float currentSpread;
    private float lastShotTime;

    [Header("Raycast")]
    public LayerMask hitMask = ~0;

    [Tooltip("Small forward offset to avoid hitting the player/camera collider immediately.")]
    public float originForwardOffset = 0.05f;

    [Tooltip("If true, after aiming from the camera, we raycast from the muzzle to the aim point to respect close cover.")]
    public bool useMuzzleOcclusion = true;

    private float nextFireTime;
    private bool isReloading;
    private Coroutine reloadCo;

    void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (cameraTransform == null)
            cameraTransform = transform;

        bulletsInMag = Mathf.Clamp(bulletsInMag, 0, magSize);
        UpdateAmmoUI();
    }

    void Update()
    {
        // Don't process input if disabled (death screen, etc.)
        if (!enabled) return;

        // Spread recovery
        if (Time.time - lastShotTime > spreadResetDelay)
            currentSpread = Mathf.MoveTowards(currentSpread, 0f, spreadRecoverSpeed * Time.deltaTime);

        // Manual reload
        if (Input.GetKeyDown(reloadKey))
            TryReload();

        if (isReloading) return;

        // Input fire
        if (automatic)
        {
            if (Input.GetKey(fireKey))
                TryShoot();
        }
        else
        {
            if (Input.GetKeyDown(fireKey))
                TryShoot();
        }
    }

    void LateUpdate()
    {
        if (cameraTransform == null) return;

        // Smooth recoil return
        recoilTarget = Vector2.Lerp(recoilTarget, Vector2.zero, recoilReturnSpeed * Time.deltaTime);
        recoilCurrent = Vector2.Lerp(recoilCurrent, recoilTarget, recoilSnappiness * Time.deltaTime);

        // Apply recoil to camera local rotation
        Quaternion baseRot = cameraTransform.localRotation;
        Quaternion recoilRot = Quaternion.Euler(-recoilCurrent.x, recoilCurrent.y, 0f);
        cameraTransform.localRotation = baseRot * recoilRot;
    }

    void TryShoot()
    {
        if (Time.time < nextFireTime) return;

        if (bulletsInMag <= 0)
        {
            if (audioSource != null && emptyClickClip != null)
                audioSource.PlayOneShot(emptyClickClip, emptyVolume);

            if (autoReloadWhenEmpty)
                TryReload();

            return;
        }

        nextFireTime = Time.time + (1f / fireRate);
        Shoot();
    }

    void Shoot()
    {
        lastShotTime = Time.time;

        // Noise
        var noise = GetComponentInParent<PlayerNoiseEmitter>();
        if (noise != null) noise.EmitGunshot();

        // Ammo
        bulletsInMag--;
        UpdateAmmoUI();

        // Animation
        if (gunAnimator != null && !string.IsNullOrEmpty(fireTrigger))
        {
            gunAnimator.ResetTrigger(fireTrigger);
            gunAnimator.SetTrigger(fireTrigger);
        }

        // Sound
        if (audioSource != null && fireClip != null)
            audioSource.PlayOneShot(fireClip, fireVolume);

        // Recoil kick
        recoilTarget.x += recoilUp;
        recoilTarget.y += Random.Range(-recoilSide, recoilSide);

        // Spread bloom on spam
        currentSpread = Mathf.Clamp(currentSpread + spreadPerShot, 0f, maxSpread);

        // Muzzle FX
        SpawnMuzzlePrefab(muzzleFlashPrefab, muzzleFlashDestroy, muzzleFlashForwardOffset);
        SpawnMuzzlePrefab(muzzleLightPrefab, muzzleLightDestroy, muzzleLightForwardOffset);

        // ---------------- Aiming + Hit ----------------
        // 1) Aim from camera center (crosshair)
        Vector3 camOrigin = cameraTransform.position + cameraTransform.forward * originForwardOffset;
        Vector3 camDir = GetSpreadDirection(); // spread around camera forward

        bool didHit = Physics.Raycast(camOrigin, camDir, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Collide);

        // Aim point is either the hit or far away
        Vector3 aimPoint = didHit ? hit.point : (camOrigin + camDir * range);

        // 2) Optional: occlusion ray from muzzle -> aimPoint (prevents shooting through close walls)
        if (useMuzzleOcclusion && muzzle != null)
        {
            Vector3 muzzleOrigin = muzzle.position;
            Vector3 muzzleDir = (aimPoint - muzzleOrigin).normalized;
            float muzzleDist = Vector3.Distance(muzzleOrigin, aimPoint);

            if (Physics.Raycast(muzzleOrigin, muzzleDir, out RaycastHit muzzleHit, muzzleDist, hitMask, QueryTriggerInteraction.Collide))
            {
                hit = muzzleHit;
                didHit = true;
                aimPoint = muzzleHit.point;
            }
        }

        // 3) Damage + VFX
        if (didHit)
        {
            var health = hit.collider.GetComponentInParent<Health>();
            bool isEnemy = (health != null);

            float mult = 1f;
            bool isHeadshot = false;

            var hitbox = hit.collider.GetComponent<Hitbox>();
            if (hitbox != null)
            {
                mult = hitbox.damageMultiplier;
                isHeadshot = (hitbox.type == HitboxType.Head);
            }

            if (isEnemy)
                health.TakeDamage(damage * mult);

            SpawnImpactVFX(hit, isEnemy, isHeadshot);
        }
    }

    void TryReload()
    {
        if (isReloading) return;
        if (bulletsInMag >= magSize) return;
        if (reserveAmmo <= 0) return;

        if (reloadCo != null) StopCoroutine(reloadCo);
        reloadCo = StartCoroutine(ReloadRoutine());
    }

    IEnumerator ReloadRoutine()
    {
        isReloading = true;

        if (gunAnimator != null && !string.IsNullOrEmpty(reloadTrigger))
        {
            gunAnimator.ResetTrigger(reloadTrigger);
            gunAnimator.SetTrigger(reloadTrigger);
        }

        if (audioSource != null && reloadClip != null)
            audioSource.PlayOneShot(reloadClip, reloadVolume);

        yield return new WaitForSeconds(reloadTime);

        int needed = magSize - bulletsInMag;
        int toLoad = Mathf.Min(needed, reserveAmmo);
        bulletsInMag += toLoad;
        reserveAmmo -= toLoad;

        UpdateAmmoUI();
        isReloading = false;
        reloadCo = null;
    }

    Vector3 GetSpreadDirection()
    {
        // currentSpread is in degrees; convert to a small cone
        float spreadRadius = Mathf.Tan(currentSpread * Mathf.Deg2Rad);
        Vector2 rand = Random.insideUnitCircle * spreadRadius;

        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;
        Vector3 up = cameraTransform.up;

        return (forward + right * rand.x + up * rand.y).normalized;
    }

    void SpawnMuzzlePrefab(GameObject prefab, float destroyTime, float forwardOffset)
    {
        if (prefab == null || muzzle == null) return;

        var pos = muzzle.position + muzzle.forward * forwardOffset;
        var rot = Quaternion.LookRotation(muzzle.forward, muzzle.up);

        var go = Instantiate(prefab, pos, rot, muzzle);
        Destroy(go, destroyTime);
    }

    void SpawnImpactVFX(RaycastHit hit, bool isEnemy, bool isHeadshot)
    {
        GameObject prefab = null;

        if (isEnemy && impactBloodPrefab != null) prefab = impactBloodPrefab;
        else if (!isEnemy && impactConcretePrefab != null) prefab = impactConcretePrefab;

        if (prefab == null) return;

        var rot = Quaternion.LookRotation(hit.normal);
        var pos = hit.point + hit.normal * impactOffset;

        var fx = Instantiate(prefab, pos, rot);
        if (isEnemy && isHeadshot) fx.transform.localScale *= 1.35f;
        Destroy(fx, impactDestroy);
    }

    public void AddReserveAmmo(int amount)
    {
        reserveAmmo += Mathf.Max(0, amount);
        UpdateAmmoUI();
    }

    public void UpdateAmmoUI()
    {
        if (ammoText != null)
            ammoText.text = $"{bulletsInMag} / {reserveAmmo}";
    }

    public void SetAmmo(int bulletsInMagValue, int reserveAmmoValue)
    {
        bulletsInMag = Mathf.Clamp(bulletsInMagValue, 0, magSize);
        reserveAmmo = Mathf.Max(0, reserveAmmoValue);
        UpdateAmmoUI();
    }

    public void ShowAmmoUI(bool show)
    {
        if (ammoText != null)
            ammoText.gameObject.SetActive(show);

        if (show)
            UpdateAmmoUI();
    }

}
