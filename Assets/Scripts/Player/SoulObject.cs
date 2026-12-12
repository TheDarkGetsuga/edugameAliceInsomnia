using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SoulObject : MonoBehaviour
{
    public enum CollectibleType
    {
        Soul,
        Health,
        Shield,
        Stamina,
        Item,
        Logos,
        LogosSurge,
        HomingFireball,
        ChainProjectile,           // NEW
        BoomerangProjectile,       // NEW
        HealingBoomerangProjectile // NEW
    }

    [Header("Collectible Type")]
    [SerializeField] private CollectibleType collectibleType = CollectibleType.Soul;

    [Header("Weapon Settings")]
    [SerializeField] private float weaponDamage = 10f;
    [SerializeField, Range(0f, 1f)] private float weaponCritChance = 0.4f;
    [SerializeField] private float maxTrackingRadius = 15f;
    [SerializeField] private Vector2 weaponKnockback = new Vector2(2f, 2f); // NEW
    [SerializeField] private int maxChainJumps = 3;                         // NEW
    [SerializeField] private ElementType damageElement = ElementType.None;  // ADDED ELEMENT TYPE

    [Header("Soul Settings")]
    [SerializeField] private int minSoulValue = 1;
    [SerializeField] private int maxSoulValue = 5;

    [Header("Item Settings")]
    [SerializeField] private string itemID;
    [SerializeField] private int itemQuantity = 1;

    [Header("Movement Settings")]
    [SerializeField] private float initialForce = 5f;
    [SerializeField] private float upwardForce = 3f;
    [SerializeField] private float trackingDelay = 1f;
    [SerializeField] private float trackingSpeed = 8f;
    [SerializeField] private float acceleration = 15f;
    [SerializeField] private float maxTrackingSpeed = 25f;
    [SerializeField] private float arcAmplitude = 0.5f; 
    [SerializeField] private float arcFrequency = 2f;   
    [SerializeField] private bool speedVariation = false;

    [Header("Visual Effects")]
    [SerializeField] private List<GameObject> spawnEffectPrefabs;
    [SerializeField] private List<GameObject> collectEffectPrefabs;

    [Header("Audio")]
    [SerializeField] private List<AudioClip> spawnSounds;
    [SerializeField] private List<AudioClip> collectSounds;
    [SerializeField, Range(0f, 1f)] private float audioVolume = 1f;
    [SerializeField] private float audioMaxDistance = 50f;

    [Header("Trail Settings")]
    [SerializeField] private TrailRenderer soulTrail;

    private Transform targetTransform;
    private Vector2 mouseFallbackDirection;
    private bool useMouseDirection = false;

    private GameManager gameManager;
    private Rigidbody2D rb;
    private bool isTracking = false;
    private bool isCollected = false;
    private bool canCollect = false;
    private float currentTrackingSpeed;
    private float arcOffsetSeed;

    // Chain & Boomerang States
    private int currentJumps = 0;
    private Transform lastHitEnemy = null;
    private float hitCooldown = 0f;
    private bool isReturning = false;
    private float damageDealt = 0f;

    private bool IsWeaponType => collectibleType == CollectibleType.LogosSurge || 
                                 collectibleType == CollectibleType.HomingFireball ||
                                 collectibleType == CollectibleType.ChainProjectile ||
                                 collectibleType == CollectibleType.BoomerangProjectile ||
                                 collectibleType == CollectibleType.HealingBoomerangProjectile;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();

        rb.gravityScale = 0.5f;
        rb.linearDamping = 1f;

        Collider2D col = GetComponent<Collider2D>();
        if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;

        gameManager = FindFirstObjectByType<GameManager>();

        arcOffsetSeed = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Start()
    {
        if (speedVariation)
        {
            float variation = Random.Range(-5f, 5f);
            maxTrackingSpeed += variation;
        }

        InitialBurst();
        PlaySpawnEffects();
        StartCoroutine(StartTrackingAfterDelay());
    }

    private void Update()
    {
        if (hitCooldown > 0) hitCooldown -= Time.deltaTime;

        if (isCollected) return;

        // Determine target based on state
        if (isReturning)
        {
            FindPlayer();
        }
        else if (IsWeaponType)
        {
            FindClosestEnemy();
        }
        else
        {
            FindPlayer();
        }

        if (isTracking) 
        {
            if (targetTransform != null)
                TrackTargetWithArc();
            else if (useMouseDirection)
                TrackDirection();
        }
    }

    private void FindPlayer()
    {
        if (targetTransform != null && targetTransform.CompareTag("Player")) return;
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) targetTransform = playerObj.transform;
    }

    private void FindClosestEnemy()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float closestDistance = Mathf.Infinity;
        float secondClosestDist = Mathf.Infinity;
        Transform closest = null;
        Transform secondClosest = null;

        // Find the closest and second closest enemies within radius
        foreach (GameObject enemy in enemies)
        {
            float dist = Vector2.Distance(transform.position, enemy.transform.position);
            if (dist <= maxTrackingRadius)
            {
                if (dist < closestDistance)
                {
                    // Push current closest to second closest
                    secondClosestDist = closestDistance;
                    secondClosest = closest;

                    closestDistance = dist;
                    closest = enemy.transform;
                }
                else if (dist < secondClosestDist)
                {
                    secondClosestDist = dist;
                    secondClosest = enemy.transform;
                }
            }
        }

        // Logic specifically for chaining to the next target
        if (collectibleType == CollectibleType.ChainProjectile && lastHitEnemy != null && closest == lastHitEnemy)
        {
            // If the closest enemy is the one we just hit, try tracking the second closest
            if (secondClosest != null)
            {
                closest = secondClosest;
            }
        }

        if (closest != null)
        {
            targetTransform = closest;
            useMouseDirection = false;
        }
        else if (!useMouseDirection && !isReturning) 
        {
            // Fallback to mouse direction if no targets found initially
            if (Camera.main != null)
            {
                Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                mouseWorldPos.z = 0f;
                mouseFallbackDirection = (mouseWorldPos - transform.position).normalized;
            }
            else
            {
                mouseFallbackDirection = Vector2.right;
            }
            
            useMouseDirection = true;
            targetTransform = null;
        }
    }

    private void InitialBurst()
    {
        Vector2 randomDirection = new Vector2(
            Random.Range(-1f, 1f),
            Random.Range(0.2f, 1f)
        ).normalized;

        rb.AddForce(randomDirection * initialForce + Vector2.up * upwardForce, ForceMode2D.Impulse);
        rb.angularVelocity = Random.Range(-180f, 180f);
    }

    private IEnumerator StartTrackingAfterDelay()
    {
        yield return new WaitForSeconds(trackingDelay);
        if (!isCollected)
        {
            isTracking = true;
            canCollect = true;
            currentTrackingSpeed = trackingSpeed;
            StartCoroutine(SmoothTransitionToTracking());
        }
    }

    private IEnumerator SmoothTransitionToTracking()
    {
        float transitionTime = 1f;
        float elapsed = 0f;
        float initialGravity = rb.gravityScale;
        float initialDrag = rb.linearDamping;

        while (elapsed < transitionTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionTime);
            rb.gravityScale = Mathf.Lerp(initialGravity, 0f, t);
            rb.linearDamping = Mathf.Lerp(initialDrag, 0f, t);
            yield return null;
        }

        rb.gravityScale = 0f;
        rb.linearDamping = 0f;
    }

    private void TrackTargetWithArc()
    {
        Vector2 toTarget = (targetTransform.position - transform.position).normalized;

        Vector2 perpendicular = new Vector2(-toTarget.y, toTarget.x);
        float arc = Mathf.Sin(Time.time * arcFrequency + arcOffsetSeed) * arcAmplitude;
        Vector2 curvedDirection = (toTarget + perpendicular * arc).normalized;

        currentTrackingSpeed = Mathf.Min(currentTrackingSpeed + acceleration * Time.deltaTime, maxTrackingSpeed);
        rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, curvedDirection * currentTrackingSpeed, Time.deltaTime * 5f);
    }

    private void TrackDirection()
    {
        currentTrackingSpeed = Mathf.Min(currentTrackingSpeed + acceleration * Time.deltaTime, maxTrackingSpeed);
        rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, mouseFallbackDirection * currentTrackingSpeed, Time.deltaTime * 5f);
    }

    private float CalculateDamage(out bool isCrit)
    {
        float rng = Random.value;
        if (rng < weaponCritChance)
        {
            isCrit = false;
            return weaponDamage + (weaponDamage * rng);
        }
        isCrit = true;
        return weaponDamage * 2f;
    }

    private void HandleCollection(GameObject collector)
    {
        if (isCollected) return;
        bool shouldDestroy = true;

        switch (collectibleType)
        {
            case CollectibleType.Soul:
                if (gameManager != null) gameManager.AddSouls(Random.Range(minSoulValue, maxSoulValue + 1));
                break;

            case CollectibleType.Health:
                if (gameManager != null) gameManager.HealPlayer(Random.Range(minSoulValue, maxSoulValue + 1));
                break;

            case CollectibleType.Shield:
                if (gameManager != null) gameManager.AddShieldToPlayer(Random.Range(minSoulValue, maxSoulValue + 1));
                break;

            case CollectibleType.Stamina:
                if (gameManager != null) gameManager.AddStaminaToPlayer(Random.Range(minSoulValue, maxSoulValue + 1));
                break;

            case CollectibleType.Item:
                if (!string.IsNullOrEmpty(itemID)) InventoryManager.Instance?.AddItem(itemID, itemQuantity);
                break;

            case CollectibleType.Logos:
                GrimoireCombat grimoire = GameObject.Find("Grimoire")?.GetComponent<GrimoireCombat>();
                if (grimoire != null) grimoire.AddLogos(Random.Range(minSoulValue, maxSoulValue + 1));
                break;

            case CollectibleType.LogosSurge:
                EnemyController logosEnemy = collector.GetComponent<EnemyController>();
                if (logosEnemy != null) logosEnemy.AddLogos(weaponDamage);
                break;

            case CollectibleType.HomingFireball:
            case CollectibleType.ChainProjectile:
            case CollectibleType.BoomerangProjectile:
            case CollectibleType.HealingBoomerangProjectile:
                EnemyController enemy = collector.GetComponent<EnemyController>();
                if (enemy != null)
                {
                    bool isCrit;
                    float finalDamage = CalculateDamage(out isCrit);
                    // ADDED ELEMENT TYPE TO TAKE DAMAGE CALL
                    enemy.ReceiveElementalAttack(finalDamage, weaponKnockback, transform.position, damageElement, isCrit);
                    damageDealt = finalDamage; // Saved for HealingBoomerang

                    if (collectibleType == CollectibleType.ChainProjectile)
                        shouldDestroy = ProcessChainBounce(collector.transform);
                    else if (collectibleType == CollectibleType.BoomerangProjectile || collectibleType == CollectibleType.HealingBoomerangProjectile)
                        shouldDestroy = ProcessBoomerangReturn();
                }
                break;
        }

        if (shouldDestroy)
        {
            isCollected = true;
            FinalizeDestruction();
        }
    }

    private bool ProcessChainBounce(Transform hitEnemyTransform)
    {
        currentJumps++;
        lastHitEnemy = hitEnemyTransform;
        hitCooldown = 0.1f; // Prevent instantly hitting the exact same enemy multiple times in one frame
        PlayCollectEffects(); 

        if (currentJumps < maxChainJumps)
        {
            targetTransform = null; // Clear to force re-acquiring next closest
            return false; // Do not destroy yet
        }
        return true; // Reached max jumps, destroy
    }

    private bool ProcessBoomerangReturn()
    {
        isReturning = true;
        targetTransform = null; // Clear so Update switches to the player smoothly
        PlayCollectEffects();
        return false; // Do not destroy on the enemy hit
    }

    private void FinalizeDestruction()
    {
        PlayCollectEffects();

        if (GetComponent<Renderer>() != null) GetComponent<Renderer>().enabled = false;
        if (GetComponent<Collider2D>() != null) GetComponent<Collider2D>().enabled = false;

        if (soulTrail != null)
        {
            soulTrail.transform.SetParent(null);
            Destroy(soulTrail.gameObject, soulTrail.time);
        }

        Destroy(gameObject);
    }

    private void PlaySpawnEffects()
    {
        if (spawnEffectPrefabs != null && spawnEffectPrefabs.Count > 0)
            Instantiate(spawnEffectPrefabs[Random.Range(0, spawnEffectPrefabs.Count)], transform.position, Quaternion.identity);

        if (spawnSounds != null && spawnSounds.Count > 0)
            Play3DSoundAtPoint(spawnSounds[Random.Range(0, spawnSounds.Count)], transform.position, audioVolume, audioMaxDistance);
    }

    private void PlayCollectEffects()
    {
        if (collectEffectPrefabs != null && collectEffectPrefabs.Count > 0)
            Instantiate(collectEffectPrefabs[Random.Range(0, collectEffectPrefabs.Count)], transform.position, Quaternion.identity);

        if (collectSounds != null && collectSounds.Count > 0)
            Play3DSoundAtPoint(collectSounds[Random.Range(0, collectSounds.Count)], transform.position, audioVolume, audioMaxDistance);
    }

    private void Play3DSoundAtPoint(AudioClip clip, Vector3 position, float volume, float maxDistance = 50f)
    {
        if (clip == null) return;

        GameObject tempGO = new GameObject("TempAudio");
        tempGO.transform.position = position;

        AudioSource aSource = tempGO.AddComponent<AudioSource>();
        aSource.clip = clip;
        aSource.volume = volume;
        aSource.spatialBlend = 1f;
        aSource.maxDistance = maxDistance;
        aSource.rolloffMode = AudioRolloffMode.Linear;
        aSource.minDistance = 1f;
        aSource.pitch = Time.timeScale;
        aSource.Play();

        Destroy(tempGO, clip.length / Mathf.Max(aSource.pitch, 0.01f));
    }

    public static GameObject SpawnSoul(Vector3 position, GameObject soulPrefab)
    {
        if (soulPrefab == null)
        {
            Debug.LogWarning("SoulObject: No soul prefab provided!");
            return null;
        }
        return Instantiate(soulPrefab, position, Quaternion.identity);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!canCollect || isCollected) return;

        // Ground Collision
        if (other.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            // Only destroy if it is purely flying blindly in a mouse direction. 
            // It will pass through ground if tracking an enemy or returning to the player.
            if (useMouseDirection && !isReturning)
            {
                FinalizeDestruction();
            }
            return;
        }

        // Returning Boomerang Logic
        if (isReturning && other.CompareTag("Player"))
        {
            if (collectibleType == CollectibleType.HealingBoomerangProjectile && gameManager != null)
            {
                gameManager.HealPlayer(Mathf.RoundToInt(damageDealt / 2f));
            }
            
            isCollected = true;
            FinalizeDestruction();
            return;
        }

        // Standard Collection Logic
        if (!IsWeaponType && other.CompareTag("Player"))
        {
            HandleCollection(other.gameObject);
        }
        else if (IsWeaponType && !isReturning && other.CompareTag("Enemy"))
        {
            // Skip collision if this is a chain projectile rapidly colliding with the same enemy within its hit cooldown window
            if (other.transform == lastHitEnemy && hitCooldown > 0) return;
            
            HandleCollection(other.gameObject);
        }
    }
}