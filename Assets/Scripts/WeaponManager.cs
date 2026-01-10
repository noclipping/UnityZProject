using System.Collections;
using UnityEngine;

public class WeaponManager : MonoBehaviour
{
    [Header("Weapons")]
    public GameObject knifeGO;
    public GameObject pistolGO;

    [Header("Keys")]
    public KeyCode knifeKey = KeyCode.Alpha1;
    public KeyCode pistolKey = KeyCode.Alpha2;

    [Header("Swap")]
    public float swapCooldown = 0.25f;

    [Header("Equip Animation (simple raise)")]
    public bool useEquipAnim = true;
    public float equipAnimTime = 0.12f;
    public Vector3 equipFromLocalOffset = new Vector3(0f, -0.25f, 0.10f);
    public Vector3 equipFromLocalEulerOffset = new Vector3(10f, 0f, 0f);

    [Header("Warmup (prevents pickup hitch)")]
    public bool warmupPistolOnStart = true;
    public bool warmupAlsoPrewarmsParticles = true;

    [Header("State (read-only)")]
    [SerializeField] private bool hasPistol = false;
    [SerializeField] private bool pistolEquipped = false;

    private float nextSwapTime;
    private HitscanGun pistolGun;

    private Vector3 knifeRestPos;
    private Quaternion knifeRestRot;
    private Vector3 pistolRestPos;
    private Quaternion pistolRestRot;

    private Coroutine equipCo;

    void Awake()
    {
        if (knifeGO != null)
        {
            knifeRestPos = knifeGO.transform.localPosition;
            knifeRestRot = knifeGO.transform.localRotation;
        }

        if (pistolGO != null)
        {
            pistolRestPos = pistolGO.transform.localPosition;
            pistolRestRot = pistolGO.transform.localRotation;

            pistolGun = pistolGO.GetComponentInChildren<HitscanGun>(true);
        }
    }

    IEnumerator Start()
    {
        // Start with knife equipped
        EquipKnife(force: true, animate: true);

        // Hide pistol until acquired
        if (!hasPistol && pistolGO != null)
            pistolGO.SetActive(false);

        // Never show ammo UI unless pistol is equipped
        if (pistolGun != null)
            pistolGun.ShowAmmoUI(false);

        // Warmup pass to prevent hitch when pistol is first acquired
        if (warmupPistolOnStart && pistolGO != null)
        {
            yield return StartCoroutine(WarmupWeapon(pistolGO));
            // If player doesn't own pistol yet, re-hide it after warmup
            if (!hasPistol)
                pistolGO.SetActive(false);
        }
    }

    void Update()
    {
        if (Time.time < nextSwapTime) return;

        if (Input.GetKeyDown(knifeKey))
        {
            EquipKnife(animate: true);
        }
        else if (Input.GetKeyDown(pistolKey))
        {
            if (hasPistol)
                EquipPistol(animate: true);
        }
    }

    // ─────────────────────────────────────────────
    // ACQUISITION
    // ─────────────────────────────────────────────

    public void AcquirePistol(bool autoEquip, int startBulletsInMag, int ignored)
    {
        hasPistol = true;

        if (pistolGO != null)
            pistolGO.SetActive(true);

        if (pistolGun == null && pistolGO != null)
            pistolGun = pistolGO.GetComponentInChildren<HitscanGun>(true);

        var inventory = GetComponent<PlayerInventory>();

        if (pistolGun != null && inventory != null)
        {
            pistolGun.bulletsInMag = Mathf.Clamp(startBulletsInMag, 0, pistolGun.magSize);
            pistolGun.reserveAmmo = inventory.pistolAmmo;
            pistolGun.ShowAmmoUI(pistolEquipped);
        }

        if (autoEquip)
            EquipPistol(force: true, animate: true);
    }

    // ─────────────────────────────────────────────
    // AMMO (CALLED BY PICKUPS)
    // ─────────────────────────────────────────────

    public void AddPistolReserveAmmo(int amount)
    {
        if (!hasPistol || pistolGun == null) return;

        pistolGun.AddReserveAmmo(amount);

        if (pistolEquipped)
            pistolGun.ShowAmmoUI(true);
    }

    // ─────────────────────────────────────────────
    // EQUIPPING
    // ─────────────────────────────────────────────

    public void EquipKnife(bool force = false, bool animate = false)
    {
        if (!force && !pistolEquipped) return;

        pistolEquipped = false;
        nextSwapTime = Time.time + swapCooldown;

        if (pistolGO != null) pistolGO.SetActive(false);
        if (knifeGO != null) knifeGO.SetActive(true);

        if (pistolGun != null)
            pistolGun.ShowAmmoUI(false);

        if (animate) StartEquipAnim(knifeGO, knifeRestPos, knifeRestRot);
        else SnapToRest(knifeGO, knifeRestPos, knifeRestRot);
    }

    public void EquipPistol(bool force = false, bool animate = false)
    {
        if (!hasPistol) return;
        if (!force && pistolEquipped) return;

        pistolEquipped = true;
        nextSwapTime = Time.time + swapCooldown;

        if (knifeGO != null) knifeGO.SetActive(false);
        if (pistolGO != null) pistolGO.SetActive(true);

        if (pistolGun != null)
            pistolGun.ShowAmmoUI(true);

        if (animate) StartEquipAnim(pistolGO, pistolRestPos, pistolRestRot);
        else SnapToRest(pistolGO, pistolRestPos, pistolRestRot);
    }

    void StartEquipAnim(GameObject weaponGO, Vector3 restPos, Quaternion restRot)
    {
        if (!useEquipAnim || weaponGO == null) return;

        if (equipCo != null) StopCoroutine(equipCo);
        equipCo = StartCoroutine(EquipAnimRoutine(weaponGO.transform, restPos, restRot));
    }

    IEnumerator EquipAnimRoutine(Transform t, Vector3 restPos, Quaternion restRot)
    {
        // start from lowered/tilted pose
        Vector3 startPos = restPos + equipFromLocalOffset;
        Quaternion startRot = restRot * Quaternion.Euler(equipFromLocalEulerOffset);

        t.localPosition = startPos;
        t.localRotation = startRot;

        float dur = Mathf.Max(0.01f, equipAnimTime);
        float time = 0f;

        while (time < dur)
        {
            time += Time.deltaTime;
            float a = Mathf.Clamp01(time / dur);

            // Smoothstep feels FPS-ish
            a = a * a * (3f - 2f * a);

            t.localPosition = Vector3.Lerp(startPos, restPos, a);
            t.localRotation = Quaternion.Slerp(startRot, restRot, a);

            yield return null;
        }

        t.localPosition = restPos;
        t.localRotation = restRot;
        equipCo = null;
    }

    void SnapToRest(GameObject weaponGO, Vector3 restPos, Quaternion restRot)
    {
        if (weaponGO == null) return;
        weaponGO.transform.localPosition = restPos;
        weaponGO.transform.localRotation = restRot;
    }

    // ─────────────────────────────────────────────
    // WARMUP (prevents hitch)
    // ─────────────────────────────────────────────

    IEnumerator WarmupWeapon(GameObject weaponGO)
    {
        // Temporarily activate so Unity can initialize shaders/animators/etc.
        bool wasActive = weaponGO.activeSelf;
        weaponGO.SetActive(true);

        // Force at least one frame so renderers/shaders get a chance to initialize
        yield return null;

        if (warmupAlsoPrewarmsParticles)
        {
            var ps = weaponGO.GetComponentsInChildren<ParticleSystem>(true);
            foreach (var p in ps)
            {
                // simulate a tiny amount; then stop/clear so nothing remains visible
                p.Simulate(0.01f, true, true, true);
                p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        // Another frame helps on some setups
        yield return null;

        weaponGO.SetActive(wasActive);
    }

    // ─────────────────────────────────────────────
    // HELPERS
    // ─────────────────────────────────────────────

    public bool HasPistol() => hasPistol;
    public bool IsPistolEquipped() => pistolEquipped;
}
