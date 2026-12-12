using UnityEngine;
using System.Collections;

public class PlayerCombat : MonoBehaviour
{
    [Header("References")]
    private Rigidbody2D rb;
    private Animator anim;
    private PlayerMovement2D movement;

    [Header("Hitboxes")]
    [SerializeField] private Collider2D meleeHitbox;
    [SerializeField] private Collider2D slamHitbox;
    [SerializeField] private Collider2D airAttackHitbox;

    [Header("Combo Settings")]
    public float comboResetTime = 0.8f;
    private int comboStep = 0;
    private float lastAttackTime;

    [Header("Attack Physics")]
    public float airAttackBoost = 6f;
    public float midAirComboBoost = 3f;
    public float slamDownForce = 25f;
    public float attackForwardBoost = 1.5f;
    public float attackForwardVelocityCap = 12f;
    public float airAttackCooldown = 0.2f;
    private float lastAirAttackTime;

    [Header("Stamina Costs")]
    public float airAttackStaminaCost = 15f;
    public float slamAttackStaminaCost = 20f;

    [Header("Attack Damage")]
    [SerializeField] private float normalAttackDamage = 15f;
    [SerializeField] private float airAttackDamage = 20f;
    [SerializeField] private float slamAttackDamage = 35f;

    [Header("Crit Settings")]
    [Range(0f, 1f)] public float critChance = 0.4f;

    [Header("Attack Knockback")]
    [SerializeField] private Vector2 normalAttackKnockback = new Vector2(5f, 2.5f);
    [SerializeField] private Vector2 airAttackKnockback = new Vector2(8f, 4f);
    [SerializeField] private Vector2 slamAttackKnockback = new Vector2(12f, 6f);

    [Header("Combat States")]
    public bool isBlocking { get; private set; }
    public float blockStartTimestamp { get; private set; }
    public bool isDead { get; private set; }

    // Public accessors for damage and knockback values
    public float NormalAttackDamage => normalAttackDamage;
    public float AirAttackDamage => airAttackDamage;
    public float SlamAttackDamage => slamAttackDamage;
    public Vector2 NormalAttackKnockback => normalAttackKnockback;
    public Vector2 AirAttackKnockback => airAttackKnockback;
    public Vector2 SlamAttackKnockback => slamAttackKnockback;

    // Crit damage getters
    public float GetNormalAttackDamage() => CalculateCritDamage(normalAttackDamage);
    public float GetAirAttackDamage() => CalculateCritDamage(airAttackDamage);
    public float GetSlamAttackDamage() => CalculateCritDamage(slamAttackDamage);

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();
        movement = GetComponent<PlayerMovement2D>();

        // Ensure hitboxes are off at start
        if (meleeHitbox) meleeHitbox.enabled = false;
        if (slamHitbox) slamHitbox.enabled = false;
        if (airAttackHitbox) airAttackHitbox.enabled = false;
    }

    private void Update()
    {
        if (isDead || movement == null) return;

        if (PlayerControlManager.Instance != null && !PlayerControlManager.Instance.CanUseSkills)
        {
            isBlocking = false; 
        }
        else
        {
            HandleInput();
        }

        UpdateAnimationStates();
    }

    private void HandleInput()
    {
        if (Input.GetMouseButtonDown(1) && anim.GetBool("IsGrounded") && movement.currentStamina > 0)
        {
            blockStartTimestamp = Time.time;
        }

        isBlocking = Input.GetMouseButton(1) && anim.GetBool("IsGrounded") && movement.currentStamina > 0;

        if (Input.GetMouseButtonDown(0) && !isBlocking)
        {
            bool isGrounded = anim.GetBool("IsGrounded");
            bool pressingUp = Input.GetKey(KeyCode.W);
            bool pressingDown = Input.GetKey(KeyCode.S);

            if (pressingUp)
            {
                if (movement.currentStamina >= airAttackStaminaCost)
                {
                    movement.currentStamina -= airAttackStaminaCost;
                    PerformAirAttack();
                }
                return;
            }

            if (pressingDown && !isGrounded)
            {
                if (movement.currentStamina >= slamAttackStaminaCost)
                {
                    movement.currentStamina -= slamAttackStaminaCost;
                    PerformSlamAttack();
                }
                return;
            }

            PerformCombo(isGrounded);
        }
    }

    private void PerformCombo(bool grounded)
    {
        if (Time.time - lastAttackTime > comboResetTime) comboStep = 0;
        lastAttackTime = Time.time;
        comboStep++;

        if (!grounded) rb.linearVelocity = new Vector2(rb.linearVelocity.x, midAirComboBoost);
        ApplyForwardAttackBoost();

        if (grounded && comboStep == 4)
        {
            PerformAirAttack();
            comboStep = 0;
            return;
        }
        
        if (!grounded && comboStep > 3) comboStep = 1;

        anim.Play("Attack" + comboStep);
        anim.SetTrigger("Attack");
        
        TriggerHitbox(meleeHitbox, 0.2f);
    }

    private void PerformAirAttack()
    {
        if (Time.time - lastAirAttackTime < airAttackCooldown) return;
        lastAirAttackTime = Time.time;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, airAttackBoost);
        ApplyForwardAttackBoost();
        
        anim.Play("AirAttack");
        anim.SetTrigger("AirAttack");

        TriggerHitbox(airAttackHitbox, 0.3f);
    }

    private void PerformSlamAttack()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, -slamDownForce);
        ApplyForwardAttackBoost();
        
        anim.Play("SlamAttack"); 
        anim.SetTrigger("Attack");

        TriggerHitbox(slamHitbox, 0.4f);
    }

    private void TriggerHitbox(Collider2D hitbox, float duration)
    {
        if (hitbox == null) return;
        StopCoroutine(nameof(HitboxRoutine));
        StartCoroutine(HitboxRoutine(hitbox, duration));
    }

    private IEnumerator HitboxRoutine(Collider2D hitbox, float duration)
    {
        hitbox.enabled = true;
        yield return new WaitForSeconds(duration);
        hitbox.enabled = false;
    }

    private void ApplyForwardAttackBoost()
    {
        float direction = transform.localScale.x >= 0f ? 1f : -1f;
        float currentSigned = rb.linearVelocity.x * direction;
        if (currentSigned >= attackForwardVelocityCap) return;
        float newSigned = Mathf.Min(currentSigned + attackForwardBoost, attackForwardVelocityCap);
        rb.linearVelocity = new Vector2(newSigned * direction, rb.linearVelocity.y);
    }

    private void UpdateAnimationStates() => anim.SetBool("IsBlocking", isBlocking);

    private float CalculateCritDamage(float baseDamage)
    {
        float rng = Random.value;
        return (rng < critChance) ? baseDamage + (baseDamage * rng) : baseDamage * 2f;
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;
        anim.SetTrigger("Die");
        rb.linearVelocity = Vector2.zero;
        if (movement != null) movement.enabled = false;
    }
}