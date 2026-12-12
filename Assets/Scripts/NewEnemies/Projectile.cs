using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    [Header("Team Settings")]
    public bool usedByPlayer = false;
    public bool usedByEnemy = true;
    private Transform owner; // The enemy that shot this

    [Header("Movement Settings")]
    public float initialSpeed = 5f;
    public float acceleration = 10f;
    public float lifeTime = 5f;
    private float currentSpeed;
    private Vector2 moveDirection;

    [Header("Collision & Damage")]
    public float explosionRadius = 2f;
    public float damage = 20f;
    [SerializeField] private ElementType damageElement = ElementType.None;
    public float knockbackForce = 5f;
    public LayerMask groundLayer;

    [Header("Parry System")]
    public bool canBeParried = true;
    public float parryStaminaCost = 15f;
    public GameObject parryVFXPrefab;
    public List<AudioClip> parrySounds = new List<AudioClip>();
    public GameObject parryRewardPrefab;
    [SerializeField] private float parrySpeedMultiplier = 1.7f;
    [SerializeField] private float parryDamageMultiplier = 2f;
    private bool isParried = false;

    [Header("Explosion Effects")]
    public List<GameObject> explosionPrefabs = new List<GameObject>();
    public bool playAllPrefabs = false; 

    [Header("Audio Settings (Random Choice)")]
    public List<AudioClip> spawnSounds = new List<AudioClip>();
    public List<AudioClip> explosionSounds = new List<AudioClip>();

    private Rigidbody2D rb;
    private bool hasExploded = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        currentSpeed = initialSpeed;
        
        // Identify who shot this (optional, but helps re-targeting)
        FindInitialOwner();
        
        CalculateDirection();
        
        // Play Random Spawn Audio
        PlayRandomSound(spawnSounds);

        // Face the direction of travel
        UpdateRotation();

        Destroy(gameObject, lifeTime);
    }

    private void FindInitialOwner()
    {
        // Find the closest enemy at the moment of spawning to set as owner
        float closestDist = Mathf.Infinity;
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach(GameObject e in enemies)
        {
            float dist = Vector2.Distance(transform.position, e.transform.position);
            if(dist < closestDist)
            {
                closestDist = dist;
                owner = e.transform;
            }
        }
    }

    void CalculateDirection()
    {
        Vector3 targetPos = transform.position;

        if (usedByEnemy)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) targetPos = player.transform.position;
        }
        else if (usedByPlayer)
        {
            // If parried, try to go back to the owner
            if (isParried && owner != null)
            {
                targetPos = owner.position;
            }
            else
            {
                targetPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                targetPos.z = 0; 
            }
        }

        moveDirection = (targetPos - transform.position).normalized;
        if (moveDirection == Vector2.zero) moveDirection = transform.right;
    }

    void FixedUpdate()
    {
        if (hasExploded) return;

        currentSpeed += acceleration * Time.fixedDeltaTime;
        rb.linearVelocity = moveDirection * currentSpeed;
        
        if (isParried) UpdateRotation();
    }

    private void UpdateRotation()
    {
        float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasExploded) return;

        // --- PARRY LOGIC ---
        if (canBeParried && !isParried && usedByEnemy)
        {
            bool isParryHit = other.CompareTag("MeleeHitbox") || other.CompareTag("SlamHitbox") || other.CompareTag("AirAttackHitbox");
            if (isParryHit)
            {
                PlayerMovement2D playerMovement = other.GetComponentInParent<PlayerMovement2D>();
                if (playerMovement != null && playerMovement.currentStamina >= parryStaminaCost)
                {
                    playerMovement.currentStamina -= parryStaminaCost;
                    HandleParry();
                    return; // Don't explode yet!
                }
            }
        }

        // --- COLLISION LOGIC ---
        if (((1 << other.gameObject.layer) & groundLayer) != 0)
        {
            Explode();
            return;
        }

        if (usedByEnemy && other.CompareTag("Player"))
        {
            Explode();
        }
        else if (usedByPlayer && other.CompareTag("Enemy"))
        {
            Explode();
        }
    }

    private void HandleParry()
    {
        isParried = true;
        usedByEnemy = false;
        usedByPlayer = true;

        // Parry VFX + SFX
        if (parryVFXPrefab != null)
            Instantiate(parryVFXPrefab, transform.position, Quaternion.identity);
        PlayRandomSound(parrySounds);

        // Apply Multipliers
        currentSpeed *= parrySpeedMultiplier;
        damage *= parryDamageMultiplier;

        // Reverse Direction towards owner
        CalculateDirection();

        if (parryRewardPrefab != null)
        {
            int count = Random.Range(2, 6);
            for (int i = 0; i < count; i++)
            {
                Vector3 randomOffset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0);
                Instantiate(parryRewardPrefab, transform.position + randomOffset, Quaternion.identity);
            }
        }

        // Optional: Reset lifetime on parry so it doesn't vanish mid-air
        CancelInvoke();
        Destroy(gameObject, lifeTime);
        
        Debug.Log("Projectile Parried!");
    }

    private void Explode()
    {
        hasExploded = true;
        rb.linearVelocity = Vector2.zero;

        // Play Random Explosion Audio
        PlayRandomSound(explosionSounds);

        HandleExplosionPrefabs();

        Collider2D[] objectsInRange = Physics2D.OverlapCircleAll(transform.position, explosionRadius);

        foreach (Collider2D col in objectsInRange)
        {
            if (usedByEnemy && col.CompareTag("Player"))
            {
                PlayerHealth pHealth = col.GetComponent<PlayerHealth>();
                if (pHealth != null) pHealth.TakeDamage(Mathf.RoundToInt(damage), this.transform, knockbackForce, 2f, false);
            }
            else if (usedByPlayer && col.CompareTag("Enemy"))
            {
                EnemyController enemy = col.GetComponent<EnemyController>();
                // If parried, we can hit the enemy
                if (enemy != null) 
                {
                    enemy.ReceiveElementalAttack(damage, new Vector2(knockbackForce, knockbackForce / 2), transform.position, damageElement, isParried);
                }
            }
        }

        Destroy(gameObject);
    }

    private void PlayRandomSound(List<AudioClip> clips)
    {
        if (clips != null && clips.Count > 0)
        {
            AudioClip clip = clips[Random.Range(0, clips.Count)];
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position);
        }
    }

    private void HandleExplosionPrefabs()
    {
        if (explosionPrefabs == null || explosionPrefabs.Count == 0) return;

        if (playAllPrefabs)
        {
            foreach (GameObject prefab in explosionPrefabs)
            {
                if (prefab != null) Instantiate(prefab, transform.position, Quaternion.identity);
            }
        }
        else
        {
            int randomIndex = Random.Range(0, explosionPrefabs.Count);
            if (explosionPrefabs[randomIndex] != null) Instantiate(explosionPrefabs[randomIndex], transform.position, Quaternion.identity);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}