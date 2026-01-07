using UnityEngine;
using UnityEngine.AI;

public class ZombieNightTuning : MonoBehaviour
{
    [Header("Multipliers (Night)")]
    public float speedMult = 1.25f;
    public float detectRangeMult = 1.35f;
    public float damageMult = 1.35f;
    public float hearingMult = 1.35f;

    [Header("Refs (auto)")]
    public DayNightCycle cycle;

    NavMeshAgent agent;
    ZombieDetection detection;
    ZombieAttack attack;
    ZombieHearing hearing;

    float baseSpeed;
    float baseDetectRange;
    int baseDamage;
    float baseHearing;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        detection = GetComponent<ZombieDetection>();
        attack = GetComponent<ZombieAttack>();
        hearing = GetComponent<ZombieHearing>();
    }

    void Start()
    {
        if (cycle == null)
            cycle = FindObjectOfType<DayNightCycle>();

        // Cache baselines
        if (agent) baseSpeed = agent.speed;
        if (detection) baseDetectRange = detection.detectRange;
        if (attack) baseDamage = attack.damage;
        if (hearing) baseHearing = hearing.hearingMultiplier;

        if (cycle != null)
        {
            cycle.OnNightChanged += HandleNightChanged;

            // Apply once immediately based on current phase
            HandleNightChanged(cycle.IsNight);
        }
        else
        {
            Debug.LogWarning("[ZombieNightTuning] No DayNightCycle found in scene.");
        }
    }

    void OnDestroy()
    {
        if (cycle != null)
            cycle.OnNightChanged -= HandleNightChanged;
    }

    void HandleNightChanged(bool isNight)
    {
        if (agent) agent.speed = isNight ? baseSpeed * speedMult : baseSpeed;

        if (detection) detection.detectRange = isNight ? baseDetectRange * detectRangeMult : baseDetectRange;

        if (attack) attack.damage = isNight ? Mathf.RoundToInt(baseDamage * damageMult) : baseDamage;

        if (hearing) hearing.hearingMultiplier = isNight ? baseHearing * hearingMult : baseHearing;
    }
}
