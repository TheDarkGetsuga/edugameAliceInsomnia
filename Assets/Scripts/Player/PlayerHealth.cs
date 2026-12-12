using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth = 100;

    [Header("Shield Settings")]
    [SerializeField] private int maxShield = 50;
    [SerializeField] private int currentShield = 50;

    [Header("UI References")]
    public DamagePopup damagePopupPrefab;

    [Header("Regeneration Settings")]
    [SerializeField] private float healthRegenDelay = 10f;
    [SerializeField] private float healthRegenRate = 0.2f;
    [SerializeField] private float healthRegenTickTime = 0.1f;

    [Header("Perfect Parry Settings")]
    [SerializeField] private float parryTimeScale = 0.3f;
    [SerializeField] private float parrySlowDuration = 0.15f;
    [SerializeField] private float parryTransitionInDuration = 0.05f;
    [SerializeField] private float parryTransitionOutDuration = 0.1f;
    [SerializeField] private List<GameObject> parryEffectPrefabs = new List<GameObject>();
    [SerializeField] private int parryFrameWindow = 10; 

    [Header("Abyssal Corruption")]
    [SerializeField, Range(0, 100)] private int abyssalCorruption = 0;

    [Header("Screenshake Settings")]
    [Range(0f, 5f)] public float screenShakeScale = 1f;

    [Header("Respawn & Death Settings")]
    [SerializeField] private Image deathFadeImage; 
    [SerializeField] private float fadeDuration = 1.0f;
    private Vector3 currentRespawnPoint;

    private float lastDamageTime;
    private Coroutine regenCoroutine;
    private Rigidbody2D rb;
    private Animator anim;
    private PlayerCombat playerCombat;
    private PlayerMovement2D movement;
    private CinemachineImpulseSource impulseSource;
    private bool isRespawning = false;

    // --- Properties ---
    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public int MaxShield => maxShield;
    public int CurrentShield => currentShield;
    public int AbyssalCorruption => abyssalCorruption;
    public int EffectiveMaxHealth => Mathf.Max(maxHealth - abyssalCorruption, 1);

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();
        playerCombat = GetComponent<PlayerCombat>();
        movement = GetComponent<PlayerMovement2D>();
        impulseSource = GetComponent<CinemachineImpulseSource>();
        currentRespawnPoint = transform.position; 
        
        if (deathFadeImage != null)
        {
            Color c = deathFadeImage.color;
            c.a = 0f;
            deathFadeImage.color = c;
        }
    }

    private void Start()
    {
        currentHealth = Mathf.Clamp(currentHealth, 0, EffectiveMaxHealth);
        currentShield = Mathf.Clamp(currentShield, 0, maxShield);
        lastDamageTime = Time.time;
    }

    // --- MINIGAME SPECIFIC DAMAGE ---
    public void TakeDamagePercentage(float percentage)
    {
        // Calculate the damage amount based on Effective Max Health
        int damageAmount = Mathf.RoundToInt(EffectiveMaxHealth * (percentage / 100f));
        
        // Feed it into the normal damage function so popups and screenshake still work
        TakeDamage(damageAmount);
    }

    public void TakeDamage(int amount)
    {
        TakeDamage(amount, null, 0, 0, false);
    }

    public void TakeDamage(int amount, Transform attacker, float horizontalForce, float verticalForce, bool isCrit = false)
    {
        if (amount <= 0 || isRespawning) return;

        // --- BLOCK & PARRY LOGIC ---
        if (playerCombat != null && playerCombat.isBlocking && movement != null && movement.currentStamina > 0)
        {
            float staminaCost = amount * 0.1f;

            if (movement.currentStamina >= staminaCost)
            {
                movement.currentStamina -= staminaCost;
                amount = 0; 
                horizontalForce *= 0.3f;
                verticalForce *= 0.3f;
                
                float timeSinceBlockStarted = Time.time - playerCombat.blockStartTimestamp;
                float parryWindowSeconds = parryFrameWindow / 60f;

                if (timeSinceBlockStarted <= parryWindowSeconds)
                {
                    EnemyController enemy = attacker != null ? attacker.GetComponent<EnemyController>() : null;
                    if (enemy != null) TriggerPerfectParry(enemy);
                }
            }
            else
            {
                float ratioBlocked = movement.currentStamina / staminaCost;
                movement.currentStamina = 0;
                amount = Mathf.RoundToInt(amount * (1f - ratioBlocked));
            }
        }

        lastDamageTime = Time.time;

        if (regenCoroutine != null)
        {
            StopCoroutine(regenCoroutine);
            regenCoroutine = null;
        }

        if (attacker != null && rb != null)
        {
            float dir = transform.position.x < attacker.position.x ? -1f : 1f;
            rb.linearVelocity = new Vector2(dir * horizontalForce, verticalForce);
        }

        if (amount > 0 && anim != null) anim.SetTrigger("Hurt");

        // Split damage into Shield vs Health and spawn popups
        if (currentShield > 0 && amount > 0)
        {
            int shieldDamage = Mathf.Min(amount, currentShield);
            currentShield -= shieldDamage;
            amount -= shieldDamage;
            
            SpawnDamagePopup(shieldDamage, isCrit, true); // White Text
        }

        if (amount > 0)
        {
            currentHealth -= amount;
            currentHealth = Mathf.Max(currentHealth, 0);
            
            SpawnDamagePopup(amount, isCrit, false); // Red Text
            
            if (currentHealth <= 0) Die();
        }

        // Trigger screenshake based on damage taken
        if (impulseSource != null && amount > 0)
        {
            float cappedDamage = Mathf.Min(amount, 100f);
            impulseSource.GenerateImpulse(Vector3.up * cappedDamage * screenShakeScale);
        }

        if (currentHealth > 0)
            regenCoroutine = StartCoroutine(HealthRegenAfterDelay());
    }

    private void SpawnDamagePopup(int amount, bool isCrit, bool isShield)
    {
        if (damagePopupPrefab != null && amount > 0)
        {
            // Slight offset so text doesn't stack perfectly if both shield and health take damage
            Vector3 randomOffset = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f), 0);
            DamagePopup popup = Instantiate(damagePopupPrefab, transform.position + Vector3.up * 1f + randomOffset, Quaternion.identity);
            popup.Setup(amount, isCrit, isShield, ElementType.None, true);
        }
    }

    private void Die()
    {
        if (isRespawning) return;
        if (anim != null) anim.SetTrigger("Die");
        StartCoroutine(DeathSequence());
    }

    private IEnumerator DeathSequence()
    {
        isRespawning = true;
        PlayerControlManager.Instance.DisableAllControls();
        if (rb != null) rb.linearVelocity = Vector2.zero;

        float elapsed = 0;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            SetFadeAlpha(elapsed / fadeDuration);
            yield return null;
        }
        SetFadeAlpha(1f);
        yield return new WaitForSeconds(2.0f);

        transform.position = currentRespawnPoint;
        currentHealth = Mathf.RoundToInt(EffectiveMaxHealth * 0.7f);
        currentShield = 0;

        elapsed = 0;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            SetFadeAlpha(1f - (elapsed / fadeDuration));
            yield return null;
        }
        SetFadeAlpha(0f);

        PlayerControlManager.Instance.EnableAllControls();
        isRespawning = false;
    }

    private void SetFadeAlpha(float alpha)
    {
        if (deathFadeImage != null)
        {
            Color c = deathFadeImage.color;
            c.a = alpha;
            deathFadeImage.color = c;
        }
    }

    public void SetRespawnPoint(Vector3 newPoint) { currentRespawnPoint = newPoint; }
    public void SetMaxHealth(int maxHp) { maxHealth = maxHp; }
    public void SetCurrentHealth(int currentHp) { currentHealth = currentHp; }
    public void SetMaxShield(int maxSh) { maxShield = maxSh; }
    public void SetCurrentShield(int currentSh) { currentShield = currentSh; }
    public void SetAbyssalCorruption(int value) { abyssalCorruption = value; }
    public void ModifyAbyssalCorruption(int delta) { SetAbyssalCorruption(abyssalCorruption + delta); }

    public void Heal(int amount)
    {
        if (amount <= 0) return;
        currentHealth = Mathf.Min(currentHealth + amount, EffectiveMaxHealth);
    }

    public void OnEnemyAttackConnected(EnemyController enemy) { }

    private void TriggerPerfectParry(EnemyController enemy)
    {
        StartCoroutine(ParryTimeSlowRoutine());
        enemy.OnSuccessfulHit();
        SpawnParryEffects();
    }

    private void SpawnParryEffects()
    {
        if (parryEffectPrefabs == null || parryEffectPrefabs.Count == 0) return;
        int numToSpawn = Random.Range(3, 7); 
        for (int i = 0; i < numToSpawn; i++)
        {
            GameObject randomPrefab = parryEffectPrefabs[Random.Range(0, parryEffectPrefabs.Count)];
            if (randomPrefab != null)
            {
                Instantiate(randomPrefab, transform.position, Quaternion.identity);
            }
        }
    }

    private IEnumerator ParryTimeSlowRoutine()
    {   
        yield return new WaitForSeconds(0.1f); 
        float originalTimeScale = Time.timeScale;

        float transitionTimer = 0f;
        while (transitionTimer < parryTransitionInDuration)
        {
            transitionTimer += Time.unscaledDeltaTime;
            float t = transitionTimer / parryTransitionInDuration;
            Time.timeScale = Mathf.Lerp(originalTimeScale, parryTimeScale, t);
            yield return null;
        }
        Time.timeScale = parryTimeScale;

        yield return new WaitForSecondsRealtime(parrySlowDuration);

        transitionTimer = 0f;
        while (transitionTimer < parryTransitionOutDuration)
        {
            transitionTimer += Time.unscaledDeltaTime;
            float t = transitionTimer / parryTransitionOutDuration;
            Time.timeScale = Mathf.Lerp(parryTimeScale, originalTimeScale, t);
            yield return null;
        }
        Time.timeScale = originalTimeScale;
    }

    public PlayerCombat GetPlayerCombat() => playerCombat;

    private IEnumerator HealthRegenAfterDelay()
    {
        yield return new WaitForSeconds(healthRegenDelay);
        while (currentHealth < EffectiveMaxHealth)
        {
            currentHealth += Mathf.CeilToInt(healthRegenRate);
            currentHealth = Mathf.Min(currentHealth, EffectiveMaxHealth);
            yield return new WaitForSeconds(healthRegenTickTime);
        }
        regenCoroutine = null;
    }
}