using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ZombieIdleWander : MonoBehaviour
{
    [Header("Wander Area")]
    public float wanderRadius = 4f;
    public float repathInterval = 0.25f;

    [Header("Move / Pause")]
    public float arriveThreshold = 0.6f;
    public float pauseMin = 0.6f;
    public float pauseMax = 2.0f;

    [Header("Idle Turning")]
    public bool turnWhilePaused = true;
    public float turnSpeed = 90f;              // degrees/sec
    public float lookJitterMin = 15f;          // random yaw change
    public float lookJitterMax = 60f;

    [Header("Dependencies")]
    public ZombieDetection detection;
    public Health health;

    private NavMeshAgent agent;
    private float nextRepathTime;
    private float pauseUntil;
    private bool hasDestination;

    private Quaternion targetLookRot;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (!detection) detection = GetComponent<ZombieDetection>();
        if (!health) health = GetComponent<Health>();
    }

    void Start()
    {
        PickNewDestination();
    }

    void Update()
    {
        if (health != null && health.IsDead) return;

        // If we’re aggro, do nothing (Chase will drive the agent)
        if (detection != null && detection.IsAggro)
        {
            hasDestination = false;
            return;
        }

        // Ensure agent can move during idle
        if (agent.isStopped) agent.isStopped = false;

        // Pausing state
        if (Time.time < pauseUntil)
        {
            if (turnWhilePaused)
                RotateInPlace();

            return;
        }

        // If no destination or agent lost it, pick one
        if (!hasDestination || !agent.hasPath)
        {
            if (Time.time >= nextRepathTime)
                PickNewDestination();

            return;
        }

        // If arrived, pause then pick a new direction / destination
        if (!agent.pathPending && agent.remainingDistance <= Mathf.Max(arriveThreshold, agent.stoppingDistance + 0.05f))
        {
            hasDestination = false;
            pauseUntil = Time.time + Random.Range(pauseMin, pauseMax);

            // choose a new “look” direction during the pause
            float yaw = Random.Range(lookJitterMin, lookJitterMax) * (Random.value < 0.5f ? -1f : 1f);
            targetLookRot = Quaternion.Euler(0f, transform.eulerAngles.y + yaw, 0f);
        }
    }

    void PickNewDestination()
    {
        nextRepathTime = Time.time + repathInterval;

        Vector3 origin = transform.position;
        Vector3 random = origin + Random.insideUnitSphere * wanderRadius;
        random.y = origin.y;

        // Find nearest NavMesh point
        if (NavMesh.SamplePosition(random, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
            hasDestination = true;
        }
        else
        {
            // Try again soon
            hasDestination = false;
        }
    }

    void RotateInPlace()
    {
        // Smoothly rotate toward the target look rotation (yaw only)
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetLookRot,
            turnSpeed * Time.deltaTime
        );
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, wanderRadius);
    }
}
