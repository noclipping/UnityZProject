using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ZombieAnimatorDriver : MonoBehaviour
{
    [Header("Refs")]
    public Animator animator;

    [Header("Animator Params")]
    public string isMovingParam = "IsMoving";
    public string isChasingParam = "IsChasing";

    [Header("Tuning")]
    public float movingVelocityThreshold = 0.05f; // lower = more sensitive

    private NavMeshAgent agent;
    private ZombieDetection detection;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        detection = GetComponent<ZombieDetection>();

        if (!animator) animator = GetComponentInChildren<Animator>();

        // Important when using in-place anims with NavMeshAgent
        if (animator) animator.applyRootMotion = false;
    }

    void Update()
    {
        if (!animator || !agent) return;

        bool isChasing = detection != null && detection.IsAggro;

        // "moving" should be true while the agent is actually travelling
        // agent.velocity is reliable even when the destination is behind a wall, etc.
        bool isMoving =
            agent.enabled &&
            agent.velocity.sqrMagnitude > (movingVelocityThreshold * movingVelocityThreshold) &&
            !agent.isStopped;

        animator.SetBool(isChasingParam, isChasing);
        animator.SetBool(isMovingParam, isMoving);
    }
}
