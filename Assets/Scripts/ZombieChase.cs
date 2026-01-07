using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ZombieChase : MonoBehaviour
{
    public Transform target;
    public float repathRate = 0.2f;
    public float stopDistance = 0f; // Set to 0 for aggressive continuous pursuit - zombie will push right up to player
    private ZombieDetection detection;

    private NavMeshAgent agent;
    private float t;

    void Awake()
    {
        detection = GetComponent<ZombieDetection>();
        agent = GetComponent<NavMeshAgent>();
    }

    void Start()
    {
        if (target == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }

        agent.stoppingDistance = stopDistance;
        
        // Set acceleration very high so zombie reaches max speed instantly
        // This prevents acceleration buildup that causes overshooting
        // Zombies should move at constant speed, not accelerate over time
        agent.acceleration = 999f; // Instant max speed, no gradual acceleration
        agent.autoBraking = false; // Disable auto-braking for aggressive continuous pursuit
    }

    void Update()
    {
        if (!target) return;

        // If not aggro, do NOT reset path. Just don�t drive the agent.
        // (IdleWander will control movement when not aggro.)
        if (detection != null && !detection.IsAggro)
            return;

        // Ensure agent is not stopped (for aggressive continuous pursuit)
        // With stopDistance = 0, zombie will push right up to player
        agent.isStopped = false;

        t += Time.deltaTime;
        if (t >= repathRate)
        {
            t = 0f;
            agent.SetDestination(target.position);
        }
    }

}
