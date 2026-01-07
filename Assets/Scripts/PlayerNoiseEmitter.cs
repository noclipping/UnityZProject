using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerNoiseEmitter : MonoBehaviour
{
    [Header("Movement Noise")]
    public float walkRadius = 4f;
    public float sprintRadius = 8f;
    public float noiseInterval = 0.35f;

    [Header("Movement Detection")]
    public float minMoveSpeed = 0.6f;
    public KeyCode sprintKey = KeyCode.LeftShift; // adjust if your controller differs

    [Header("Gun Noise")]
    public float pistolShotRadius = 25f;

    [Header("Crouch / Slow Move Noise (speed-based)")]
    public float crouchSpeedThreshold = 1.2f;     // below this = crouch/slow
    public float crouchRadius = 1.25f;            // “barely outside player”
    public float crouchNoiseInterval = 0.55f;     // quieter + less frequent

    float nextMoveNoiseTime;
    Rigidbody rb;
    public void EmitCustomNoise(float radius)
    {
        NoiseSystem.Emit(transform.position, radius, transform, 0.25f);
    }
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        EmitFootstepsAuto();
    }

    // Called by gun when firing
    public void EmitGunshot(float radiusOverride = -1f)
    {
        float r = radiusOverride > 0f ? radiusOverride : pistolShotRadius;
        NoiseSystem.Emit(transform.position, r, transform);
    }

    
    void EmitFootstepsAuto()
    {
        // If your controller uses RB velocity, keep this.
        float speed = rb.velocity.magnitude;
        if (speed < minMoveSpeed) return;

        bool sprinting = Input.GetKey(sprintKey);

        // Slow movement = crouch/stealth tier
        if (!sprinting && speed <= crouchSpeedThreshold)
        {
            if (Time.time < nextMoveNoiseTime) return;

            NoiseSystem.Emit(transform.position, crouchRadius, transform);
            nextMoveNoiseTime = Time.time + crouchNoiseInterval;
            return;
        }

        // Normal walk/sprint tier
        if (Time.time < nextMoveNoiseTime) return;

        float r = sprinting ? sprintRadius : walkRadius;
        NoiseSystem.Emit(transform.position, r, transform);
        nextMoveNoiseTime = Time.time + noiseInterval;
    }
}
