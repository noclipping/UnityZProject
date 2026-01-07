using UnityEngine;
using UnityEngine.AI;

public class Health : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("Death")]
    [SerializeField] private bool isDead;   // <-- field (Header works)
    public bool IsDead => isDead;           // <-- property (no Header)

    public Animator animator;               // drag zombie animator here
    public string deathTrigger = "Die";     // must match Animator trigger
    public float destroyAfter = 8f;
    public float disableCollidersAfter = 0.8f;

    private NavMeshAgent agent;
    private MonoBehaviour[] scriptsToDisable;
    private Collider[] colliders;
    private ZombieAudio zombieAudio;

    void Awake()
    {
        currentHealth = maxHealth;
        zombieAudio = GetComponent<ZombieAudio>();

        agent = GetComponent<NavMeshAgent>();
        colliders = GetComponentsInChildren<Collider>();

        // disable every MonoBehaviour on this object EXCEPT Health
        scriptsToDisable = GetComponents<MonoBehaviour>();
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        currentHealth -= amount;

        // play pain if still alive after taking the hit
        if (currentHealth > 0f)
        {
            if (zombieAudio) zombieAudio.PlayPain();
            return;
        }

        Die();
    }


    void Die()
    {
        if (isDead) return;
        isDead = true;

        // stop movement
        if (agent) agent.isStopped = true;

        // play death anim
        if (animator && !string.IsNullOrEmpty(deathTrigger))
            animator.SetTrigger(deathTrigger);

        // disable AI/attack scripts on the zombie object
        foreach (var mb in scriptsToDisable)
        {
            if (mb != null && mb != this)
                mb.enabled = false;
        }

        // optionally turn off colliders after a short moment
        Invoke(nameof(DisableColliders), disableCollidersAfter);

        // play death audio
        zombieAudio.PlayDeath();

        // despawn
        Destroy(gameObject, destroyAfter);
    }

    void DisableColliders()
    {
        if (colliders == null) return;
        foreach (var c in colliders)
            if (c) c.enabled = false;
    }
}
