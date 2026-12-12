using UnityEngine;
using System.Collections;

public class EnemyDetection : MonoBehaviour
{
    [Header("Detection Settings")]
    [SerializeField] private float detectionRange = 6f;
    [SerializeField] private float chaseStopRange = 10f;

    [Header("Combat Settings")]
    [SerializeField] private float combatStartRange = 1.2f; 
    [SerializeField] private float destroyDelay = 3f;

    [Header("Chase Cooldown")]
    [SerializeField] private float chaseCooldownTime = 3f;

    [Header("References")]
    [SerializeField] private EnemyPatrol patrolScript;

    private Transform playerTransform;
    private float chaseCooldownTimer = 0f;
    private bool canChase = true;
    private bool isChasing = false;
    private bool combatStarted = false;

    private void Awake()
    {
        if (patrolScript == null)
            patrolScript = GetComponent<EnemyPatrol>();
    }

    private void Update()
    {
        // Stop all logic once combat begins
        if (combatStarted) return;

        FindPlayerIfExists();
        if (playerTransform == null) return;

        float distance = Vector2.Distance(transform.position, playerTransform.position);

        // --- Combat Trigger ---
        if (distance <= combatStartRange)
        {
            TriggerCombat();
            return;
        }

        // --- Detection & Chasing ---
        if (distance <= detectionRange && canChase)
        {
            if (!isChasing)
            {
                isChasing = true;
                patrolScript.StartChase(playerTransform);
            }
        }
        else
        {
            if (isChasing)
            {
                StartChaseCooldown();
            }
        }

        // Stop chasing after running too far away
        if (isChasing && distance >= chaseStopRange)
        {
            StartChaseCooldown();
        }

        HandleChaseCooldown();
    }

    private void FindPlayerIfExists()
    {
        if (playerTransform != null) return;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
            playerTransform = p.transform;
    }

    private void StartChaseCooldown()
    {
        if (!isChasing) return;

        isChasing = false;
        canChase = false;
        chaseCooldownTimer = chaseCooldownTime;
        patrolScript.StopChase();
    }

    private void HandleChaseCooldown()
    {
        if (!canChase)
        {
            chaseCooldownTimer -= Time.deltaTime;
            if (chaseCooldownTimer <= 0)
            {
                canChase = true;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (combatStarted) return;

        if (collision.CompareTag("Player"))
        {
            TriggerCombat();
        }
    }

    private void TriggerCombat()
    {
        combatStarted = true;

        // Stop all movement & chasing
        patrolScript.StopChase();
        patrolScript.enabled = false;

        // Tell CombatManager that combat is starting
        patrolScript.CatchPlayer();

        // Destroy after delay so CombatManager has time to switch camera etc.
        StartCoroutine(DestroyAfterDelay());
    }

    private IEnumerator DestroyAfterDelay()
    {
        yield return new WaitForSeconds(destroyDelay);
        Destroy(gameObject);
    }

    // ---------------------------------------------------------
    // GIZMOS
    // ---------------------------------------------------------
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, combatStartRange);

        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, chaseStopRange);
    }
}
