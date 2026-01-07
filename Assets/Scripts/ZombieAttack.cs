using UnityEngine;
using UnityEngine.AI;

public class ZombieAttack : MonoBehaviour
{
    [Header("Attack")]
    public float attackRange = 1.7f;
    public float attackCooldown = 1.2f;
    public int damage = 10;

    [Header("Animation")]
    public Animator animator;
    public string attackTriggerName = "Attack";

    [Header("Target")]
    public Transform target;

    private NavMeshAgent agent;
    private float nextAttackTime;

    // cache these so we can check death states if you added them
    private Health zombieHealth;
    private PlayerHealth playerHealth;
    private ZombieDetection detection;

    void Awake()
    {
        detection = GetComponent<ZombieDetection>();
        agent = GetComponent<NavMeshAgent>();
        zombieHealth = GetComponent<Health>();

        if (!animator) animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        if (target == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player) target = player.transform;
        }

        if (target != null)
        {
            playerHealth = target.GetComponent<PlayerHealth>();
            if (playerHealth == null) playerHealth = target.GetComponentInParent<PlayerHealth>();
        }
    }

    void Update()
    {
        if (target == null) return;
        if (detection != null && !detection.IsAggro) return;

        // don’t attack if zombie is dead
        if (zombieHealth != null && zombieHealth.IsDead) return;

        float dist = Vector3.Distance(transform.position, target.position);

        if (dist <= attackRange)
        {
            FaceTarget();

            if (Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;

                if (animator && !string.IsNullOrEmpty(attackTriggerName))
                    animator.SetTrigger(attackTriggerName);
            }
        }
        
    }

    void FaceTarget()
    {
        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;

        Quaternion rot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 10f);
    }

    // Call this from an Animation Event on the attack clip.
    public void DealDamage()
    {
        if (target == null) return;
        if (zombieHealth != null && zombieHealth.IsDead) return;

        // only deal damage if still in range at the moment of impact
        float dist = Vector3.Distance(transform.position, target.position);
        if (dist > attackRange) return;

        if (playerHealth == null)
        {
            playerHealth = target.GetComponent<PlayerHealth>();
            if (playerHealth == null) playerHealth = target.GetComponentInParent<PlayerHealth>();
        }

        if (playerHealth != null)
            playerHealth.TakeDamage(damage, transform.position);
    }
}
