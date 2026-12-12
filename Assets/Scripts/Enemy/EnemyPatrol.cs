using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyPatrol : MonoBehaviour
{
    public enum EnemyState { Patrol, Chase, Combat, Idle }
    public EnemyState state = EnemyState.Patrol;

    [Header("Patrol Points (X-Y Coordinates)")]
    public List<Vector2> patrolPoints = new List<Vector2>();
    public float pointTolerance = 0.2f;
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;

    [Header("Turning")]
    public float transformX = 1f;
    public float smoothTurnTime = 0.12f;

    [Header("Jumping / Obstacle Detection")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.12f;
    public LayerMask groundLayer;
    public LayerMask obstacleLayer;
    public float obstacleCheckDistance = 0.6f;
    public float jumpForce = 6f;
    public float jumpCooldown = 0.8f;

    [Header("Catching Player")]
    public float catchDistance = 0.7f;

    [Header("Combat")]
    //public List<GameObject> PossibleEnemyPrefabs = new List<GameObject>();
    public GameObject combatPrefab;
    private int patrolIndex = 0;
    private float lastJumpTime = -99f;

    private Rigidbody2D rb;
    private Transform player;
    private float turnVelocity = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void FixedUpdate()
    {
        switch (state)
        {
            case EnemyState.Patrol:
                PatrolMovement();
                break;

            case EnemyState.Chase:
                ChaseMovement();
                break;

            case EnemyState.Combat:
            case EnemyState.Idle:
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                break;
        }
    }

    #region PATROL LOGIC
    private void PatrolMovement()
    {
        if (patrolPoints.Count == 0) return;

        Vector2 currentPos = transform.position;
        Vector2 target = patrolPoints[patrolIndex];
        float dist = Vector2.Distance(currentPos, target);

        if (dist <= pointTolerance)
        {
            patrolIndex = (patrolIndex + 1) % patrolPoints.Count;
            target = patrolPoints[patrolIndex];
        }

        float dir = Mathf.Sign(target.x - currentPos.x);
        MoveHorizontally(patrolSpeed * dir);
        SmoothTurn(dir);
        CheckObstacleAndJump();
    }
    #endregion

    #region CHASE LOGIC
    private void ChaseMovement()
    {
        if (player == null)
        {
            StopChase();
            return;
        }

        float dir = Mathf.Sign(player.position.x - transform.position.x);
        MoveHorizontally(chaseSpeed * dir);
        SmoothTurn(dir);
        CheckObstacleAndJump();

        // Catch player?
        if (Vector2.Distance(transform.position, player.position) <= catchDistance)
            CatchPlayer();
    }
    #endregion

    #region MOVEMENT HELPERS
    private void MoveHorizontally(float speed)
    {
        rb.linearVelocity = new Vector2(
            Mathf.MoveTowards(rb.linearVelocity.x, speed, 40f * Time.fixedDeltaTime),
            rb.linearVelocity.y
        );
    }

    private void SmoothTurn(float dir)
    {
        float desired = dir >= 0 ? Mathf.Abs(transformX) : -Mathf.Abs(transformX);
        Vector3 scale = transform.localScale;

        float smoothed = Mathf.SmoothDamp(
            scale.x, desired,
            ref turnVelocity,
            Mathf.Max(0.001f, smoothTurnTime)
        );

        transform.localScale = new Vector3(smoothed, scale.y, scale.z);
    }

    private void CheckObstacleAndJump()
    {
        if (groundCheck == null) return;

        bool grounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        Vector2 forward = transform.right * Mathf.Sign(transform.localScale.x);
        RaycastHit2D hit = Physics2D.Raycast(
            groundCheck.position, forward, obstacleCheckDistance, obstacleLayer
        );

        if (hit.collider != null && grounded && Time.time >= lastJumpTime + jumpCooldown)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
            rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            lastJumpTime = Time.time;
        }
    }
    #endregion

    #region CHASE API
    public void StartChase(Transform playerTransform)
    {
        player = playerTransform;
        state = EnemyState.Chase;
    }

    public void StopChase()
    {
        player = null;
        state = EnemyState.Patrol;
    }
    #endregion

    #region COMBAT
    public void CatchPlayer()
    {
        state = EnemyState.Combat;
        rb.linearVelocity = Vector2.zero;

        if (CombatManager.Instance != null)
            CombatManager.Instance.StartCombat(gameObject);
    }
    #endregion

    #region GIZMOS
    private void OnDrawGizmosSelected()
    {
        if (patrolPoints != null)
        {
            Gizmos.color = Color.cyan;
            foreach (var p in patrolPoints)
                Gizmos.DrawSphere(p, 0.1f);
        }

        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);

            Gizmos.color = Color.red;
            Vector3 fwd = groundCheck.right * Mathf.Sign(transform.lossyScale.x);
            Gizmos.DrawLine(groundCheck.position, groundCheck.position + fwd * obstacleCheckDistance);
        }
    }
    #endregion
}
