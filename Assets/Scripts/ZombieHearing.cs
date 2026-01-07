using UnityEngine;

public class ZombieHearing : MonoBehaviour
{
    public float hearingMultiplier = 1f; // later per zombie type

    ZombieDetection detection;
    Health health;
    Transform playerTarget;

    void Awake()
    {
        detection = GetComponent<ZombieDetection>();
        health = GetComponent<Health>();
    }

    void OnEnable()
    {
        NoiseSystem.OnNoise += HandleNoise;
    }

    void OnDisable()
    {
        NoiseSystem.OnNoise -= HandleNoise;
    }

    void HandleNoise(Vector3 pos, float radius, Transform source)
    {
        if (health != null && health.IsDead) return;

        float r = radius * hearingMultiplier;
        float dist = Vector3.Distance(transform.position, pos);

        if (dist <= r)
        {
            // Make sure detection has a target
            if (detection != null)
            {
                detection.ForceAggro(source); // we’ll add this method
            }
        }
    }
}
