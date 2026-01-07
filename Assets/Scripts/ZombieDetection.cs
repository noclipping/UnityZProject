using UnityEngine;

public class ZombieDetection : MonoBehaviour
{
    [Header("Debug Vision")]
    public bool drawVisionGizmos = true;
    public Color idleVisionColor = new Color(0f, 1f, 0f, 0.15f);
    public Color spottingVisionColor = new Color(1f, 1f, 0f, 0.25f);
    public Color aggroVisionColor = new Color(1f, 0f, 0f, 0.35f);

    [Header("Target")]
    public Transform target;

    [Header("Detection (Vision)")]
    public float detectRange = 12f;
    [Range(1f, 179f)] public float visionFOV = 110f; // cone angle
    public float checkInterval = 0.10f;
    public LayerMask losMask = ~0;     // set in inspector
    public Vector3 eyeOffset = new Vector3(0f, 1.6f, 0f);

    [Header("Spotting (Must be seen for X sec)")]
    public float spotTimeToAggro = 1.0f;     // seconds of continuous/accumulated sight to aggro
    public float spotDecayRate = 1.25f;      // per-second decay when not seen (higher = faster decay)
    [Tooltip("If true, spotting accumulates while seen and decays while unseen. If false, it must be continuous time.")]
    public bool allowAccumulation = true;

    [Header("Lose Aggro")]
    public float loseSightDelay = 10f;  // once aggro, how long after last seen before de-aggro
    public float hardLoseRange = 45f;

    public bool IsAggro { get; private set; }

    // debug
    [Range(0f, 1f)] public float spotProgress; // 0..1

    private float lastSeenTime;
    private float nextCheckTime;

    private Health health;
    private ZombieAudio zombieAudio; // rename so it doesn't clash with Component.audio
    private bool aggroSoundPlayed;

    void Awake()
    {
        health = GetComponent<Health>();
        zombieAudio = GetComponent<ZombieAudio>();
    }

    void Start()
    {
        if (target == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player) target = player.transform;
        }
    }

    void Update()
    {
        if (target == null) return;
        if (health != null && health.IsDead) return;

        // Throttle checks for performance
        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + checkInterval;

        float dist = Vector3.Distance(transform.position, target.position);

        // Hard drop if very far away
        if (IsAggro && dist >= hardLoseRange)
        {
            IsAggro = false;
            aggroSoundPlayed = false;
            spotProgress = 0f;
            return;
        }

        // Evaluate vision this tick
        bool canSee = (dist <= detectRange) && IsInVisionCone() && HasLineOfSight();

        if (!IsAggro)
        {
            HandleSpotting(canSee);

            if (spotProgress >= 1f)
            {
                IsAggro = true;
                lastSeenTime = Time.time;

                if (!aggroSoundPlayed && zombieAudio != null)
                {
                    aggroSoundPlayed = true;
                    zombieAudio.PlayAggro();
                }
            }
        }
        else
        {
            // already aggro: update last seen time if we still see the player
            if (canSee)
                lastSeenTime = Time.time;

            float sinceSeen = Time.time - lastSeenTime;
            if (sinceSeen > loseSightDelay)
            {
                IsAggro = false;
                aggroSoundPlayed = false;
                spotProgress = 0f; // optional: reset spot meter after de-aggro
            }
        }
    }

    void HandleSpotting(bool canSee)
    {
        if (spotTimeToAggro <= 0.01f)
        {
            spotProgress = canSee ? 1f : 0f;
            return;
        }

        float dt = checkInterval; // since we’re throttled, treat this as our tick delta

        if (canSee)
        {
            // build spotting
            spotProgress += dt / spotTimeToAggro;
            spotProgress = Mathf.Clamp01(spotProgress);
        }
        else
        {
            if (allowAccumulation)
            {
                // decay spotting (lets player re-hide)
                spotProgress -= dt * spotDecayRate / spotTimeToAggro;
                spotProgress = Mathf.Clamp01(spotProgress);
            }
            else
            {
                // must be continuous sight
                spotProgress = 0f;
            }
        }
    }

    bool IsInVisionCone()
    {
        Vector3 from = transform.position + eyeOffset;
        Vector3 to = GetTargetAimPoint();

        Vector3 toTarget = to - from;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.0001f) return true;

        Vector3 forward = transform.forward;
        forward.y = 0f;

        float angle = Vector3.Angle(forward.normalized, toTarget.normalized);
        return angle <= (visionFOV * 0.5f);
    }

    bool HasLineOfSight()
    {
        Vector3 from = transform.position + eyeOffset + transform.forward * 0.35f;
        Vector3 to = GetTargetAimPoint();

        Vector3 dir = to - from;
        float dist = dir.magnitude;
        if (dist <= 0.01f) return true;
        dir /= dist;

        Debug.DrawLine(from, to, Color.red, 0.1f);

        if (Physics.Raycast(from, dir, out RaycastHit hit, dist, losMask, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.transform.root.CompareTag("Player");
        }

        return false;
    }

    Vector3 GetTargetAimPoint()
    {
        // prefer capsule center
        var cc = target.GetComponent<CapsuleCollider>();
        if (cc != null) return target.TransformPoint(cc.center);

        // else any collider bounds center
        var anyCol = target.GetComponentInChildren<Collider>();
        if (anyCol != null) return anyCol.bounds.center;

        // fallback
        return target.position + new Vector3(0f, 1.2f, 0f);
    }

    // Noise system or other triggers can call this.
    public void ForceAggro(Transform newTarget)
    {
        if (health != null && health.IsDead) return;

        if (newTarget != null) target = newTarget;

        IsAggro = true;
        lastSeenTime = Time.time;
        spotProgress = 1f;
        // optional aggro sound here if you want
    }
    void OnDrawGizmosSelected()
    {
        if (!drawVisionGizmos) return;

        Vector3 origin = transform.position + eyeOffset;

        float halfFOV = visionFOV * 0.5f;

        // Pick color based on state
        Color col =
            IsAggro ? aggroVisionColor :
            (spotProgress > 0f ? spottingVisionColor : idleVisionColor);

        Gizmos.color = col;

        // Draw vision arc
        int segments = 30;
        Vector3 prevPoint = origin;

        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.Lerp(-halfFOV, halfFOV, i / (float)segments);
            Quaternion rot = Quaternion.Euler(0f, angle, 0f);
            Vector3 dir = rot * transform.forward;

            Vector3 point = origin + dir * detectRange;

            if (i > 0)
                Gizmos.DrawLine(prevPoint, point);

            prevPoint = point;
        }

        // Draw left/right bounds
        Vector3 leftDir = Quaternion.Euler(0f, -halfFOV, 0f) * transform.forward;
        Vector3 rightDir = Quaternion.Euler(0f, halfFOV, 0f) * transform.forward;

        Gizmos.DrawLine(origin, origin + leftDir * detectRange);
        Gizmos.DrawLine(origin, origin + rightDir * detectRange);

        // Draw line to player if within range
        if (target != null)
        {
            float dist = Vector3.Distance(transform.position, target.position);
            if (dist <= detectRange)
            {
                Gizmos.color = Color.white;
                Gizmos.DrawLine(origin, GetTargetAimPoint());
            }
        }
    }

}
