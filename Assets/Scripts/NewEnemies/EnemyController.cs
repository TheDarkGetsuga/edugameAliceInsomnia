using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Cinemachine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(EnemyElementalSystem))]
public class EnemyController : MonoBehaviour
{
    [Header("References")]
    public Animator anim;
    private Transform player;
    private Rigidbody2D rb;
    private PlayerHealth playerHealth;
    private PlayerCombat playerCombat;
    private CinemachineImpulseSource impulseSource;
    private EnemyElementalSystem elementalSystem;

    [Header("UI References")]
    public DamagePopup damagePopupPrefab;
    public Canvas enemyUICanvas;
    public Image healthBarFill;
    public Image armorBarOutline;
    public Image logosBarFill; 
    public float uiVisibilityRange = 7f;

    [Header("Health Settings")]
    public float maxHealth = 100f;
    private float currentHealth;

    [Header("Armor Settings")]
    public float maxArmor = 50f;
    private float currentArmor;
    [SerializeField] private bool enableArmorRegen = true;
    [SerializeField] private float armorRegenDelay = 5f;
    [SerializeField] private float armorRegenRate = 2f;
    private bool armorBroken = false;
    private float lastDamageTime;

    [Header("Logos Settings")] 
    public float maxLogos = 100f;
    private float currentLogos = 0f;
    [SerializeField] private float logosDepletionDelay = 3f;
    [SerializeField] private float logosDepletionRate = 5f;
    private float lastLogosAddTime;

    [Header("Knockback Resistance")]
    [Range(0f, 1f)] public float baseKnockbackResistance = 0f;
    private float knockbackResistanceModifier = 0f;

    [Header("Death Rewards")]
    [SerializeField] private DeathReward[] deathRewards = new DeathReward[0];
    [SerializeField] private float deathAnimationDuration = 1.0f;

    [Header("Enemy Combat Settings")]
    public float baseDamage = 10f;
    [Range(0f, 1f)] public float critChance = 0.4f;
    public Collider2D meleeHitbox;
    public bool spawnsProjectile = false; 
    public GameObject projectilePrefab; 
    
    [Header("Movement Settings")]
    public float baseMoveSpeed = 3f;
    private float moveSpeedMultiplier = 1f;
    public float stopDistance = 1.5f;
    public bool isFlying = false;
    public float flightGroundClearance = 2f; 
    public float flightAvoidanceForce = 1.5f; 
    public Transform feetCheck;
    public LayerMask groundLayer;

    [Header("Flying Strafe Settings")]
    public float strafeIntensity = 2f;
    public float strafeFrequency = 1.5f;
    private float strafeTimer;

    [Header("Aggro & Detection")]
    public float detectionRange = 10f;
    public float attackRange = 2f;
    public float chasePatienceTime = 3f;
    private float currentChaseTimer;
    private Vector2 originalPosition;

    [Header("Behavior Modifiers")]
    [Range(0f, 1f)] public float blockChance = 0.2f;
    public float blockDuration = 2f;
    public float attackMomentum = 5f;
    private float blockTimer;
    private float combatDecisionTimer;

    [Header("Aggressiveness")]
    [Range(0f, 1f)] public float aggressiveness;
    public float minDesiredDistance = 1.2f;
    public float maxDesiredDistance = 3.5f;

    [Header("Screenshake Settings")]
    [Range(0f, 5f)] public float screenShakeScale = 1f;

    [Header("Animation & Timing")]
    public int attackPreviewFrames = 15; 
    private int attackPreviewTimer;
    private bool isAttackWinding;
    private float animationTriggerCooldown; 

    [Header("Animator Parameters")]
    public string movingBool = "IsMoving";
    public string blockingBool = "IsBlocking";
    public string attackTrigger = "Attack";
    public string hitTrigger = "TakeHit";
    public string deathTrigger = "Die";

    [Header("Minigame Settings")]
    public Subject enemySubject;
    public Difficulty enemyDifficulty;
    public GameObject[] logosRewardPrefabs;

    public bool isDead = false;
    private float attackCooldownTimer;
    private float stunTimer;

    public enum EnemyState { Idle, Chasing, Attacking, Blocking, Returning, Stunned, Frozen, Dead }
    public EnemyState currentState = EnemyState.Idle;

    private bool isAggroed = false;
    private int logosRewardsToSpawn;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        elementalSystem = GetComponent<EnemyElementalSystem>();
        
        currentHealth = maxHealth;
        currentArmor = maxArmor;
        currentLogos = 0f;
        lastDamageTime = Time.time;
        originalPosition = transform.position;
        strafeTimer = Random.Range(0f, 5f); 

        if (isFlying) rb.gravityScale = 0;
        if (meleeHitbox != null) meleeHitbox.enabled = false;
        FindPlayer();
        
        UpdateUI();
        if (enemyUICanvas != null) enemyUICanvas.enabled = false; 
    }

    void Update()
    {
        if (isDead || currentState == EnemyState.Frozen) return; // Halt logic if frozen
        if (player == null) { FindPlayer(); return; }
        
        UpdateUI_Visibility();
        UpdateTimers();
        HandleArmorRegen();
        HandleLogosDepletion(); 
        HandleStates();
        UpdateAnimations();
    }

    // --- State Accessors for Elements ---
    public bool HasShield() => currentArmor > 0;
    public void SetSpeedMultiplier(float mult) => moveSpeedMultiplier = mult;
    public void SetKnockbackResistanceModifier(float mod) => knockbackResistanceModifier = mod;
    public float GetActualKnockbackResistance() => Mathf.Clamp01(baseKnockbackResistance + knockbackResistanceModifier);
    public void AdjustMaxLogos(float amount) { maxLogos += amount; UpdateUI(); }
    public void MultiplyLogosDepletionDelay(float mult) => logosDepletionDelay *= mult;

    public void StartFreeze(float duration)
    {
        currentState = EnemyState.Frozen;
        rb.linearVelocity = Vector2.zero;
        if (anim != null) anim.speed = 0; // Pause animation
    }

    public void EndFreeze()
    {
        if (currentState == EnemyState.Frozen && !isDead)
        {
            currentState = EnemyState.Chasing;
            if (anim != null) anim.speed = 1;
        }
    }

    // --- Combat Inputs ---
    
    // Call this from player hitboxes instead of TakeDamage directly
    public void ReceiveElementalAttack(float rawDamage, Vector2 knockback, Vector3 attackerPos, ElementType attackElement = ElementType.None, bool isCrit = false)
    {
        if (isDead) return;
        if (currentState == EnemyState.Blocking) rawDamage *= 0.2f;

        // Send to Elemental System first to process multipliers, status effects, and reactions
        elementalSystem.ProcessAttack(rawDamage, attackElement, isCrit, knockback, attackerPos);
    }

    // Elemental System calls this after calculating final multipliers
    public void ProcessFinalDamage(float finalDamage, ElementType element, bool isReaction, bool isCrit, Vector2 knockback, Vector3 attackerPos)
    {
        if (isDead) return;

        // Roll for crit if this is a DoT (Burning) or if it inherited a crit from the player
        if (isCrit) finalDamage *= 2f; 

        // Apply knockback (Freeze gives immunity)
        if (currentState != EnemyState.Frozen && knockback != Vector2.zero)
        {
            float knockbackDirection = transform.position.x < attackerPos.x ? -1f : 1f;
            float actualResistance = GetActualKnockbackResistance();
            Vector2 finalKnockback = new Vector2(
                knockback.x * knockbackDirection * (1f - actualResistance),
                knockback.y * (1f - actualResistance)
            );
            rb.AddForce(finalKnockback, ForceMode2D.Impulse);
        }

        // Deal Damage
        float originalAmount = finalDamage; 
        if (currentArmor > 0)
        {
            float armorDamage = Mathf.Min(finalDamage, currentArmor);
            currentArmor -= armorDamage;
            finalDamage -= armorDamage;
            SpawnDamagePopup(Mathf.RoundToInt(armorDamage), isCrit, true, element, isReaction);
            if (currentArmor <= 0) armorBroken = true;
        }

        if (finalDamage > 0)
        {
            currentHealth -= finalDamage;
            SpawnDamagePopup(Mathf.RoundToInt(finalDamage), isCrit, false, element, isReaction);
        }

        UpdateUI(); 
        lastDamageTime = Time.time;

        if (currentHealth <= 0) Die();
        else if (currentState != EnemyState.Blocking && currentState != EnemyState.Frozen)
        {
            currentState = EnemyState.Stunned;
            stunTimer = 0.4f;
            if (anim != null) anim.SetTrigger(hitTrigger);
        }

        if (impulseSource != null && originalAmount > 0)
            impulseSource.GenerateImpulse(Vector3.up * originalAmount * screenShakeScale);
    }

    private void UpdateUI()
    {
        if (healthBarFill != null) healthBarFill.fillAmount = currentHealth / maxHealth;
        if (armorBarOutline != null) armorBarOutline.fillAmount = currentArmor / maxArmor;
        if (logosBarFill != null) logosBarFill.fillAmount = currentLogos / maxLogos; 
    }

    private void UpdateUI_Visibility()
    {
        if (enemyUICanvas != null && player != null)
        {
            float distanceToPlayer = Vector2.Distance(transform.position, player.position);
            enemyUICanvas.enabled = distanceToPlayer <= uiVisibilityRange;
        }
    }

    public void AddLogos(float amount)
    {
        if (isDead) return;
        currentLogos = Mathf.Clamp(currentLogos + amount, 0, maxLogos);
        lastLogosAddTime = Time.time;
        UpdateUI();
        if (currentLogos >= maxLogos)
        {
            currentLogos = maxLogos; 
            QuestionMinigameManager.Instance.TryStartMinigame(this);
        }
    }

    private void HandleLogosDepletion()
    {
        if (currentLogos > 0 && Time.time - lastLogosAddTime > logosDepletionDelay)
        {
            currentLogos -= logosDepletionRate * Time.deltaTime;
            currentLogos = Mathf.Max(currentLogos, 0);
            UpdateUI();
        }
    }

    public void ApplyMinigameResult(float damagePercentage, int rewardCount)
    {
        // Consume 1 Logos Stock per the new logic
        elementalSystem.ConsumeLogosStock();

        float damageToTake = maxHealth * (damagePercentage / 100f);
        currentHealth -= damageToTake;
        logosRewardsToSpawn = (rewardCount / 5)+3;
        
        for (int i = 0; i < logosRewardsToSpawn; i++)
        {
            if (logosRewardPrefabs.Length > 0)
            {
                GameObject prefab = logosRewardPrefabs[Random.Range(0, logosRewardPrefabs.Length)];
                Vector3 spawnOffset = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f);
                Instantiate(prefab, transform.position + spawnOffset, Quaternion.identity);
            }
        }

        currentLogos = 0f;
        ResetLogos(); 

        if (currentHealth <= 0) Die();
    }

    public void ResetLogos()
    {
        currentLogos = 0; 
    }

    private void HandleStates()
    {
        float distanceToPlayer = Vector2.Distance(transform.position, player.position);
        float actualSpeed = baseMoveSpeed * moveSpeedMultiplier;

        switch (currentState)
        {
            case EnemyState.Idle:
                rb.linearVelocity = Vector2.zero;
                if (distanceToPlayer <= detectionRange)
                {
                    currentState = EnemyState.Chasing;
                    SetAggroState(true);
                }
                break;

            case EnemyState.Chasing:
            case EnemyState.Attacking:
                if (distanceToPlayer > detectionRange)
                {
                    currentChaseTimer -= Time.deltaTime;
                    if (currentChaseTimer <= 0)
                    {
                        currentState = EnemyState.Returning;
                        SetAggroState(false);
                        break;
                    }
                }
                else currentChaseTimer = chasePatienceTime;

                combatDecisionTimer -= Time.deltaTime;
                if (combatDecisionTimer <= 0 && distanceToPlayer < attackRange + 1f)
                {
                    combatDecisionTimer = Random.Range(1f, 3f);
                    if (Random.value <= blockChance)
                    {
                        blockTimer = blockDuration;
                        currentState = EnemyState.Blocking;
                        break;
                    }
                }

                float desiredDistance = Mathf.Lerp(maxDesiredDistance, minDesiredDistance, aggressiveness);
                
                if (distanceToPlayer <= attackRange && attackCooldownTimer <= 0) ExecuteAttack();
                
                MoveTowards(player.position, distanceToPlayer, desiredDistance, actualSpeed);
                
                if (!isFlying && currentState == EnemyState.Attacking && attackCooldownTimer <= 0) 
                    currentState = EnemyState.Chasing;
                break;

            case EnemyState.Blocking:
                rb.linearVelocity = Vector2.zero;
                blockTimer -= Time.deltaTime;
                if (blockTimer <= 0) currentState = EnemyState.Chasing;
                break;

            case EnemyState.Stunned:
                rb.linearVelocity *= 0.98f; 
                stunTimer -= Time.deltaTime;
                if (stunTimer <= 0) currentState = EnemyState.Chasing;
                break;

            case EnemyState.Returning:
                float distHome = Vector2.Distance(transform.position, originalPosition);
                if (distanceToPlayer <= detectionRange) { currentState = EnemyState.Chasing; SetAggroState(true); break; }
                if (distHome <= 0.5f) currentState = EnemyState.Idle;
                else MoveTowards(originalPosition, distHome, 0.1f, actualSpeed);
                break;
        }
    }

    private void ExecuteAttack()
    {
        if (animationTriggerCooldown > 0) return; 
        
        currentState = EnemyState.Attacking;
        if (!isFlying)
        {
            rb.linearVelocity = Vector2.zero;
            float facingDir = Mathf.Sign(transform.localScale.x);
            rb.AddForce(new Vector2(facingDir * attackMomentum, 0), ForceMode2D.Impulse);
        }

        isAttackWinding = true;
        attackPreviewTimer = attackPreviewFrames;
        if (anim != null) anim.SetTrigger(attackTrigger);
        
        animationTriggerCooldown = 1.0f; 
        attackCooldownTimer = 2.0f; 
    }

    private void UpdateTimers()
    {
        if (attackCooldownTimer > 0) attackCooldownTimer -= Time.deltaTime;
        if (animationTriggerCooldown > 0) animationTriggerCooldown -= Time.deltaTime;

        if (isAttackWinding)
        {
            attackPreviewTimer--;
            if (attackPreviewTimer <= 0)
            {
                isAttackWinding = false;
                ActivateHitbox();
                
                if (spawnsProjectile && projectilePrefab != null)
                {
                    Instantiate(projectilePrefab, transform.position, Quaternion.identity);
                }
            }
        }
    }

    private void MoveTowards(Vector2 target, float distance, float stopAt, float currentSpeed)
    {
        if (isFlying)
        {
            strafeTimer += Time.deltaTime * strafeFrequency;
            Vector2 dirToTarget = (target - (Vector2)transform.position).normalized;
            Vector2 perpendicularDir = new Vector2(-dirToTarget.y, dirToTarget.x);
            float strafeOffset = Mathf.Sin(strafeTimer) * strafeIntensity;
            Vector2 avoidance = CalculateFlyingAvoidance();
            Vector2 moveDir = Vector2.zero;

            if (distance > stopAt)
                moveDir = (dirToTarget + (perpendicularDir * strafeOffset) + avoidance).normalized;
            else
                moveDir = ((perpendicularDir * strafeOffset) + avoidance).normalized;

            rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, moveDir * currentSpeed, Time.deltaTime * 3f);
            FaceTowards(target);
            return;
        }

        if (CheckWallCollision()) { rb.linearVelocity = new Vector2(0, rb.linearVelocity.y); return; }
        Vector2 gDirection = (target - (Vector2)transform.position).normalized;
        gDirection.y = 0; 
        
        if (distance > stopAt)
            rb.linearVelocity = new Vector2(gDirection.x * currentSpeed, rb.linearVelocity.y);
        else
            rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, Time.deltaTime * 5f);
            
        FaceTowards(target);
    }

    private Vector2 CalculateFlyingAvoidance()
    {
        Vector2 avoidance = Vector2.zero;
        int numRays = 8;
        float angleStep = 360f / numRays;
        
        for (int i = 0; i < numRays; i++)
        {
            float angle = i * angleStep;
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            RaycastHit2D hit = Physics2D.Raycast(transform.position, dir, flightGroundClearance, groundLayer);
            
            if (hit.collider != null)
            {
                float distanceRatio = 1f - (hit.distance / flightGroundClearance);
                avoidance -= dir * distanceRatio;
            }
        }
        
        return avoidance * flightAvoidanceForce;
    }

    private void FaceTowards(Vector2 target)
    {
        float dirX = target.x > transform.position.x ? 1 : -1;
        transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x) * dirX, transform.localScale.y, transform.localScale.z);
        if (enemyUICanvas != null)
        {
            enemyUICanvas.transform.localScale = new Vector3(dirX > 0 ? 1 : -1, 1, 1) * 0.01f; 
        }
    }

    private bool CheckWallCollision() => feetCheck != null && Physics2D.OverlapCircle(feetCheck.position, 0.1f, groundLayer);

    private void FindPlayer()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) 
        { 
            player = p.transform; 
            playerHealth = p.GetComponent<PlayerHealth>();
            playerCombat = p.GetComponent<PlayerCombat>();
            impulseSource = p.GetComponent<CinemachineImpulseSource>();
        }
    }

    private void HandleArmorRegen()
    {
        if (enableArmorRegen && !armorBroken && currentArmor < maxArmor && Time.time - lastDamageTime > armorRegenDelay)
        {
            currentArmor += armorRegenRate * Time.deltaTime;
            currentArmor = Mathf.Clamp(currentArmor, 0, maxArmor);
            UpdateUI(); 
        }
    }

    private void SpawnDamagePopup(int amount, bool isCrit, bool isArmor, ElementType element, bool isReaction)
    {
        if (damagePopupPrefab != null && amount > 0)
        {
            Vector3 randomOffset = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f), 0);
            DamagePopup popup = Instantiate(damagePopupPrefab, transform.position + Vector3.up * 1f + randomOffset, Quaternion.identity);
            popup.Setup(amount, isCrit, isArmor, element, isReaction);
        }
    }

    private void ActivateHitbox()
    {
        if (meleeHitbox != null)
        {
            meleeHitbox.enabled = true;
            Invoke(nameof(DeactivateHitbox), 0.15f);
        }
    }

    private void DeactivateHitbox() => meleeHitbox.enabled = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Player taking damage from enemy
        if (other.CompareTag("Player") && meleeHitbox.enabled)
        {
            float rng = Random.value;
            bool isCrit = rng >= (1f - critChance);
            float dmg = isCrit ? baseDamage * 2f : baseDamage + (baseDamage * rng);
            
            if (playerHealth != null)
                playerHealth.TakeDamage(Mathf.RoundToInt(dmg), this.transform, 6f, 3f, isCrit); 
            OnSuccessfulHit();
            DeactivateHitbox();
        }

        // Taking damage from Player Combat 
        // NOTE: Defaulting to ElementType.None until player scripts are updated!
        if (other.CompareTag("MeleeHitbox") && playerCombat != null) 
            ReceiveElementalAttack(playerCombat.GetNormalAttackDamage(), playerCombat.NormalAttackKnockback, other.transform.position, ElementType.None, false);
        else if (other.CompareTag("SlamHitbox") && playerCombat != null) 
            ReceiveElementalAttack(playerCombat.GetSlamAttackDamage(), playerCombat.SlamAttackKnockback, other.transform.position, ElementType.None, false);
        else if (other.CompareTag("AirAttackHitbox") && playerCombat != null) 
            ReceiveElementalAttack(playerCombat.GetAirAttackDamage(), playerCombat.AirAttackKnockback, other.transform.position, ElementType.None, false);
    }

    public void OnSuccessfulHit() => aggressiveness = Mathf.Clamp01(aggressiveness + 0.05f);

    private void SetAggroState(bool aggro)
    {
        if (aggro && !isAggroed)
        {
            isAggroed = true;
            //if (BGMManager.Instance != null) BGMManager.Instance.AddAggro();
        }
        else if (!aggro && isAggroed)
        {
            isAggroed = false;
            //if (BGMManager.Instance != null) BGMManager.Instance.RemoveAggro();
        }
    }

    private void SpawnDeathRewards()
    {
        if (deathRewards == null || deathRewards.Length == 0) return;
        foreach (DeathReward reward in deathRewards)
        {
            if (reward.rewardPrefab == null || Random.value > reward.spawnChance) continue;
            int spawnCount = Random.Range(reward.minCount, reward.maxCount + 1);
            for (int i = 0; i < spawnCount; i++) Instantiate(reward.rewardPrefab, transform.position, Quaternion.identity);
        }
    }

    private void Die()
    {
        isDead = true;
        currentState = EnemyState.Dead;
        rb.linearVelocity = Vector2.zero;
        SetAggroState(false);
        SpawnDeathRewards();
        if (enemyUICanvas != null) enemyUICanvas.enabled = false; 
        if (anim != null) anim.SetTrigger(deathTrigger);
        GetComponent<Collider2D>().enabled = false;
        this.enabled = false;
        StartCoroutine(DestroyAfterDeathAnimation());
    }

    private IEnumerator DestroyAfterDeathAnimation()
    {
        yield return new WaitForSeconds(deathAnimationDuration);
        Destroy(gameObject);
    }

    private void UpdateAnimations()
    {
        if (anim == null) return;
        bool isMoving = rb.linearVelocity.magnitude > 0.2f;
        anim.SetBool(movingBool, isMoving && currentState != EnemyState.Stunned && currentState != EnemyState.Frozen);
        anim.SetBool(blockingBool, currentState == EnemyState.Blocking);
    }

    private void OnDestroy() => SetAggroState(false);
}

[System.Serializable]
public class DeathReward
{
    public GameObject rewardPrefab;
    [Range(0f, 1f)] public float spawnChance = 1f;
    public int minCount = 0;
    public int maxCount = 1;
}