using System.Collections;
using UnityEngine;

public class KnifeWeapon : MonoBehaviour
{
    [Header("Input")]
    public KeyCode attackKey = KeyCode.Mouse0;

    [Header("Attack")]
    public float attackRange = 1.6f;      // how far forward we can hit
    public float sphereRadius = 0.35f;    // "thickness" of the swing hit check
    public float attackCooldown = 0.45f;
    public float damage = 45f;

    [Tooltip("If true, only one thing can be hit per swing.")]
    public bool singleHitPerSwing = true;

    [Header("Aim / Origin")]
    [Tooltip("Usually PlayerCamera transform.")]
    public Transform cameraTransform;
    [Tooltip("Forward offset so we don't start inside the player.")]
    public float originForwardOffset = 0.10f;

    [Header("Hit Filtering")]
    public LayerMask hitMask = ~0;
    public QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip swingWhooshClip;
    [Range(0f, 1f)] public float swingVolume = 0.9f;

    public AudioClip hitFleshClip; // squelch
    [Range(0f, 1f)] public float fleshVolume = 0.95f;

    public AudioClip hitWorldClip; // clank
    [Range(0f, 1f)] public float worldVolume = 0.9f;

    [Header("VFX")]
    public GameObject bloodImpactPrefab;      // e.g. IMP_Blood
    public GameObject worldImpactPrefab;      // optional: sparks/metal hit
    public float impactDestroy = 1.5f;
    public float impactOffset = 0.01f;

    [Header("Fake Swing Animation")]
    [Tooltip("The transform we rotate to fake a slash. Usually your Knife model or WeaponRoot child.")]
    public Transform swingTransform;

    public Vector3 swingEuler = new Vector3(-70f, 25f, 10f);   // slash direction
    public float swingInTime = 0.06f;   // wind/snap
    public float swingOutTime = 0.10f;  // return

    [Header("Damage Timing")]
    [Tooltip("Delay after swing starts before we do the hit check.")]
    public float hitDelay = 0.03f;

    [Header("Noise (Optional)")]
    public bool emitNoise = true;
    public float knifeNoiseRadius = 1.5f;

    [Header("Debug")]
    public bool drawDebug = true;
    public float debugDrawTime = 0.15f;

    private bool isSwinging;
    private float nextAttackTime;
    private Quaternion swingStartLocalRot;

    void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (cameraTransform == null)
            cameraTransform = Camera.main != null ? Camera.main.transform : transform;

        if (swingTransform == null)
            swingTransform = transform;

        swingStartLocalRot = swingTransform.localRotation;
    }

    void OnEnable()
    {
        // Ensure we don't resume mid-swing if you swap weapons
        isSwinging = false;
        swingTransform.localRotation = swingStartLocalRot;
    }

    void Update()
    {
        // Don't process input if disabled (death screen, etc.)
        if (!enabled) return;
        
        if (Input.GetKeyDown(attackKey))
            TryAttack();
    }

    void TryAttack()
    {
        if (Time.time < nextAttackTime) return;
        if (isSwinging) return;

        nextAttackTime = Time.time + attackCooldown;
        StartCoroutine(SwingRoutine());
    }

    IEnumerator SwingRoutine()
    {
        isSwinging = true;

        // audio: whoosh
        if (audioSource != null && swingWhooshClip != null)
            audioSource.PlayOneShot(swingWhooshClip, swingVolume);

        // noise
        if (emitNoise)
        {
            var noise = GetComponentInParent<PlayerNoiseEmitter>();
            if (noise != null)
            {
                // If you already have a helper method like EmitKnife(), use that instead.
                // Otherwise, call a generic emitter if you made one.
                // Minimal assumption: there's an EmitCustom(radius) method - if not, just delete this block.
                noise.EmitCustomNoise(knifeNoiseRadius);
            }
        }

        // animate in
        yield return RotateLocalBy(swingTransform, swingStartLocalRot, swingStartLocalRot * Quaternion.Euler(swingEuler), swingInTime);

        // wait before hit check (lets the swing feel timed)
        if (hitDelay > 0f)
            yield return new WaitForSeconds(hitDelay);

        DoHitCheck();

        // animate out
        yield return RotateLocalBy(swingTransform, swingTransform.localRotation, swingStartLocalRot, swingOutTime);

        // snap exactly to start
        swingTransform.localRotation = swingStartLocalRot;
        isSwinging = false;
    }

    void DoHitCheck()
    {
        if (cameraTransform == null) return;

        Vector3 origin = cameraTransform.position + cameraTransform.forward * originForwardOffset;
        Vector3 dir = cameraTransform.forward;

        if (drawDebug)
        {
            Debug.DrawLine(origin, origin + dir * attackRange, Color.green, debugDrawTime);
            DrawDebugSphere(origin + dir * attackRange, sphereRadius, Color.cyan, debugDrawTime);
        }

        RaycastHit hit;
        bool didHit = Physics.SphereCast(origin, sphereRadius, dir, out hit, attackRange, hitMask, triggerInteraction);

        if (!didHit) return;

        // enemy check (anything with Health counts as "flesh")
        Health health = hit.collider.GetComponentInParent<Health>();

        if (health != null && !health.IsDead)
        {
            health.TakeDamage(damage);

            // squelch sound
            if (audioSource != null && hitFleshClip != null)
                audioSource.PlayOneShot(hitFleshClip, fleshVolume);

            // blood vfx
            if (bloodImpactPrefab != null)
                SpawnImpact(bloodImpactPrefab, hit);

            return;
        }

        // world hit
        if (audioSource != null && hitWorldClip != null)
            audioSource.PlayOneShot(hitWorldClip, worldVolume);

        if (worldImpactPrefab != null)
            SpawnImpact(worldImpactPrefab, hit);
    }

    void SpawnImpact(GameObject prefab, RaycastHit hit)
    {
        Vector3 pos = hit.point + hit.normal * impactOffset;
        Quaternion rot = Quaternion.LookRotation(hit.normal);
        GameObject fx = Instantiate(prefab, pos, rot);
        Destroy(fx, impactDestroy);
    }

    IEnumerator RotateLocalBy(Transform t, Quaternion from, Quaternion to, float time)
    {
        if (time <= 0.0001f)
        {
            t.localRotation = to;
            yield break;
        }

        float el = 0f;
        while (el < time)
        {
            el += Time.deltaTime;
            float a = Mathf.Clamp01(el / time);
            t.localRotation = Quaternion.Slerp(from, to, a);
            yield return null;
        }

        t.localRotation = to;
    }

    void DrawDebugSphere(Vector3 center, float radius, Color color, float duration)
    {
        // quick-n-dirty debug circle approximation (not a real gizmo)
        // keeps it runtime visible like Debug.DrawLine
        int steps = 18;
        float step = 360f / steps;

        Vector3 prev = center + (Vector3.right * radius);
        for (int i = 1; i <= steps; i++)
        {
            float ang = step * i * Mathf.Deg2Rad;
            Vector3 next = center + new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius);
            Debug.DrawLine(prev, next, color, duration);
            prev = next;
        }
    }
}
