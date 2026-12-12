using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;

public class PlayerMovement2D : MonoBehaviour
{
[Header("Animation")]
public Animator anim;

[Header("Movement Settings")]
public float moveSpeed = 12f;
public float acceleration = 80f;
public float deceleration = 20f;
public float jumpForce = 20f;
public int maxAirJumps = 1;

[Header("Run Settings")]
public float runSpeedMultiplier = 1.5f;
public float runStaminaDrain = 10f;

[Header("Crouch Settings")]
public float crouchSpeedMultiplier = 0.5f;
public float crouchHeightMultiplier = 0.5f;
public float uncrouchJumpLeap = 0.1f; 

[Header("Dash & Slide Settings")]
public float dashPower = 40f;
public float dashCooldown = 0.2f;
public int maxAirDashes = 1;
public float slidePower = 25f;
public float slideDuration = 0.4f;

[Header("Wall Settings")]
public float wallSlideSpeed = 2f;
public float wallJumpForceX = 22f;
public float wallJumpForceY = 20f;

[Header("Ledge Settings")]
public Transform ledgeCheck;
public float ledgeGrabDetectionRadius = 0.3f;
public Vector2 ledgeClimbOffset = new Vector2(0.5f, 1.5f);
private bool isLedgeGrabbing = false;
private Vector2 ledgePos;
private float wallSlideDisableTimer = 0f;

[Header("Ladder Settings")]
public LayerMask ladderLayer;
public float climbSpeed = 8f;

[Header("Checks")]
public Transform feetCheck;
public Transform wallCheck;
public Transform ceilingCheck; 
public float checkRadius = 0.2f;
public LayerMask groundLayer;

[Header("Visual Effects")]
public GameObject groundJumpEffectPrefab;
public GameObject airJumpEffectPrefab;
public GameObject landEffectPrefab;
public GameObject groundDashEffectPrefab;
public GameObject airDashEffectPrefab;
public GameObject dashGhostPrefab;

[Header("Camera Shake Settings")]
public float landShakeThreshold = -15f;

[Header("Gliding Settings")]
public float maxStamina = 100f;
public float staminaDrainPerTick = 0.5f;
public float glideFallSpeed = -2f;
public GameObject glideVFXPrefab;
public List<AudioClip> glideStartSounds;
public AudioClip glideEndSound;
[Range(0f, 1f)] public float glideSoundVolume = 1f;

[Header("Glide UI Settings")]
public CanvasGroup staminaBarGroup;
public Image staminaFillImage;
public float fadeSpeed = 5f;
public float maxFillAmount = 0.27f;

[Header("Dash Sound Settings")]
public List<AudioClip> dashSounds;
[Range(0f, 1f)] public float dashSoundVolume = 1f;

[Header("Stamina Costs")]
public float wallJumpStaminaCost = 15f;
public float airJumpStaminaCost = 10f;
public float airDashStaminaCost = 20f;

[Header("Grapple Settings")]
public float grappleRange = 15f;
public float grappleSpeed = 25f;
public float grappleAccelerationTime = 0.4f;
public float grappleStaminaCost = 25f;
public LayerMask grappleLayer;
public Material grappleRopeMaterial;
public AnimationCurve grappleAccelerationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

[Header("Grapple Sound Effects")]
public AudioClip grappleStartSound;
public AudioClip grappleEndSound;
[Range(0f, 1f)] public float grappleSoundVolume = 1f;

// State Bools
private bool isGrappling;
private bool isGrounded;
private bool isTouchingWall;
private bool isWallSliding;
private bool facingRight = true;
private bool isGliding = false;
private bool isDashing = false;
private bool isRunning = false;
private bool isSliding = false;
private bool isCrouching = false;
private bool isNearLadder = false;
private bool isClimbing = false;
private bool isCeilingBlocked = false;

// Collider Resizing
private CapsuleCollider2D col;
private Vector2 originalColliderSize;
private Vector2 originalColliderOffset;

// Trackers
private Vector2 grapplePoint;
private float grappleStartTime;
private LineRenderer grappleLine;
private Rigidbody2D rb;
private float defaultGravity;

private int airJumpsRemaining;
private int airDashesRemaining;
private bool canDash = true;

private float wallJumpFacingLockTimer = 0f;
private Vector2 moveInput;
private float lastYVelocity;

private CinemachineImpulseSource impulseSource;
private CinemachineFollow cinemachineFollow;
private Vector3 defaultFollowOffset;
private Coroutine offsetRoutine;

public float currentStamina;
private GameObject activeGlideVFX;
private Vector3 staminaUIOriginalScale;

private HashSet<GameObject> disabledGrappleNodes = new HashSet<GameObject>();
    private PlayerCombat playerCombat;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();
        impulseSource = GetComponent<CinemachineImpulseSource>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
        playerCombat = GetComponent<PlayerCombat>();
    defaultGravity = rb.gravityScale;
    currentStamina = maxStamina;

    if(col != null)
    {
        originalColliderSize = col.size;
        originalColliderOffset = col.offset;
    }

    CinemachineCamera cam = FindFirstObjectByType<CinemachineCamera>();
    if (cam != null)
    {
        cinemachineFollow = cam.GetComponent<CinemachineFollow>();
        if (cinemachineFollow != null)
            defaultFollowOffset = cinemachineFollow.FollowOffset;
    }

    if (staminaBarGroup != null)
        staminaBarGroup.alpha = 0;

    if (staminaFillImage != null)
    {
        staminaFillImage.type = Image.Type.Filled;
        staminaFillImage.fillMethod = Image.FillMethod.Radial360;
        staminaFillImage.fillAmount = 0f;
    }

    if (staminaBarGroup != null)
        staminaUIOriginalScale = staminaBarGroup.transform.localScale;
        
    grappleLine = gameObject.AddComponent<LineRenderer>();
    grappleLine.positionCount = 0;
    grappleLine.material = grappleRopeMaterial;
    grappleLine.startWidth = 0.05f;
    grappleLine.endWidth = 0.05f;
    grappleLine.startColor = Color.green;
    grappleLine.endColor = Color.green;
    grappleLine.sortingLayerName = "Foreground";
    grappleLine.sortingOrder = 10;
}

private void Update()
{
    isGrounded = Physics2D.OverlapCircle(feetCheck.position, checkRadius, groundLayer);
    isTouchingWall = Physics2D.OverlapCircle(wallCheck.position, checkRadius, groundLayer);
    isNearLadder = Physics2D.OverlapCircle(transform.position, checkRadius * 3, ladderLayer);
    
    if(ceilingCheck != null)
        isCeilingBlocked = Physics2D.OverlapCircle(ceilingCheck.position, checkRadius, groundLayer);

    if (isGrounded && lastYVelocity < landShakeThreshold && landEffectPrefab)
        Instantiate(landEffectPrefab, feetCheck.position, Quaternion.identity);

    if (isGrounded)
    {
        airJumpsRemaining = maxAirJumps;
        airDashesRemaining = maxAirDashes;
        StopGlide();

        if (!isGliding && !isRunning && !isDashing)
        {
            currentStamina += 0.2f;
            currentStamina = Mathf.Min(currentStamina, maxStamina);
        }
    }
    
    if (CanMove())
    {
        HandleMovementInput();
    }
    else
    {
        moveInput = Vector2.zero;
        if (isGliding) StopGlide();
    }

    // Handle Wall Slide Disable Timer
    if (wallSlideDisableTimer > 0) wallSlideDisableTimer -= Time.deltaTime;

    isWallSliding = isTouchingWall && !isGrounded && moveInput.x != 0 && wallSlideDisableTimer <= 0 && !isLedgeGrabbing;
    
    HandleLedgeDetection();
    HandleGlideUI();
    UpdateAnimations();

    if (wallJumpFacingLockTimer > 0)
        wallJumpFacingLockTimer -= Time.deltaTime;
    else if (CanMove() && !isClimbing && !isSliding && !isLedgeGrabbing)
    {
        if (Mathf.Abs(rb.linearVelocity.x) < 2f && moveInput.x == 0)
        {
            FaceMouse();
        }
        else if (moveInput.x != 0)
        {
            if (moveInput.x > 0 && !facingRight) Flip();
            else if (moveInput.x < 0 && facingRight) Flip();
        }
    }
        
    lastYVelocity = rb.linearVelocity.y;
}

private void HandleLedgeDetection()
{
    if (isGrounded || isClimbing || isGrappling) return;

    bool wallAtLevel = Physics2D.OverlapCircle(wallCheck.position, checkRadius, groundLayer);
    bool wallAtLedge = Physics2D.OverlapCircle(ledgeCheck.position, ledgeGrabDetectionRadius, groundLayer);

    if (wallAtLevel && !wallAtLedge && rb.linearVelocity.y < 0 && !isLedgeGrabbing)
    {
        //StartLedgeGrab();
    }
}

private void StartLedgeGrab()
{
    isLedgeGrabbing = true;
    rb.linearVelocity = Vector2.zero;
    rb.gravityScale = 0;
    
    float direction = facingRight ? 1 : -1;
    RaycastHit2D hit = Physics2D.Raycast(ledgeCheck.position, Vector2.down, 1f, groundLayer);
    if (hit)
    {
        ledgePos = new Vector2(hit.point.x - (0.5f * direction), hit.point.y - 0.5f);
        transform.position = ledgePos;
    }
}

private void HandleMovementInput()
{
    float moveX = 0f;
    if (Input.GetKey(KeyCode.A)) moveX = -1f;
    if (Input.GetKey(KeyCode.D)) moveX = 1f;
    moveInput = new Vector2(moveX, 0f);

    if (isLedgeGrabbing)
    {
        if (Input.GetKeyDown(KeyCode.S))
        {
            isLedgeGrabbing = false;
            wallSlideDisableTimer = 0.1f;
            rb.gravityScale = defaultGravity;
            return;
        }

        bool isPressingBackwards = (facingRight && moveInput.x < 0) || (!facingRight && moveInput.x > 0);
        if (isPressingBackwards && Input.GetKeyDown(KeyCode.W))
        {
            isLedgeGrabbing = false;
            rb.gravityScale = defaultGravity;
            WallJump();
            return;
        }

        if (Input.GetKeyDown(KeyCode.W) && !isPressingBackwards)
        {
            StartCoroutine(ClimbLedgeRoutine());
            return;
        }

        return; 
    }

    if (isGrounded && Input.GetKeyDown(KeyCode.S))
    {
        bool wallNear = Physics2D.OverlapCircle(wallCheck.position + (Vector3.down * 0.5f), checkRadius, groundLayer);
        //if (wallNear) StartLedgeGrab();
    }

    // 1. Ladder Climbing Logic
    if (isNearLadder && Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.1f && !isDashing)
    {
        isClimbing = true;
        isRunning = false;
    }
    else if (!isNearLadder && isClimbing)
    {
        if (rb.linearVelocity.y > 0) anim.SetTrigger("ClimbFinish");
        isClimbing = false;
    }

    if (isClimbing && Input.GetKeyDown(KeyCode.Space))
    {
        isClimbing = false;
    }

    // 2. Crouching & Sliding Hitbox Logic
    bool wantsToCrouch = Input.GetKey(KeyCode.S) && isGrounded && !isClimbing;
    
    if (wantsToCrouch || isSliding || (isCrouching && isCeilingBlocked))
    {
        if (!isCrouching) SetCrouch(true);
    }
    else
    {
        if (isCrouching) SetCrouch(false);
    }

    // 3. Grapple
    if (Input.GetKeyDown(KeyCode.F) && !isGrappling && currentStamina >= grappleStaminaCost)
    {
        TryStartGrapple();
    }

    // 4. Jump
        if (Input.GetKeyDown(KeyCode.W) && !isCrouching && (playerCombat == null || !playerCombat.isBlocking))
        {
            if (isWallSliding)
            {
                if (currentStamina >= wallJumpStaminaCost)
                {
                    currentStamina -= wallJumpStaminaCost;
                    WallJump();
                }
            }
            else if (isGrounded)
            {
                Jump(true);
            }
            else if (airJumpsRemaining > 0)
            {
                if (currentStamina >= airJumpStaminaCost)
                {
                    currentStamina -= airJumpStaminaCost;
                    Jump(false);
                    airJumpsRemaining--;
                }
            }
        }

    // 5. Dash & Slide
    if (Input.GetKeyDown(KeyCode.LeftShift) && canDash && !isClimbing && !isCrouching)
    {
        if (isGrounded && currentStamina >= airDashStaminaCost)
        {
            currentStamina -= airDashStaminaCost;
            StartCoroutine(SlideRoutine());
        }
        else if (airDashesRemaining > 0 && currentStamina >= airDashStaminaCost)
        {
            currentStamina -= airDashStaminaCost;
            StartCoroutine(DashRoutine());
            airDashesRemaining--;
        }
    }

    // 6. Run detection
    if (isGrounded && !isDashing && Input.GetKey(KeyCode.LeftShift) && Mathf.Abs(moveInput.x) > 0 && !isSliding && !isCrouching)
    {
        if (currentStamina > 0)
        {
            isRunning = true;
            currentStamina -= runStaminaDrain * Time.deltaTime;
        }
        else isRunning = false;
    }
    else
    {
        isRunning = false;
    }

    // 7. Glide
    if (Input.GetKeyDown(KeyCode.Space) && !isGrounded && !isClimbing)
    {
        if (!isGliding && currentStamina > 0)
            StartGlide();
        else if (isGliding)
            StopGlide();
    }

    if (isGliding)
    {
        currentStamina -= staminaDrainPerTick;
        if (currentStamina <= 0)
        {
            currentStamina = 0;
            StopGlide();
        }
    }
}

private IEnumerator ClimbLedgeRoutine()
{
    anim.SetTrigger("ClimbFinish");
    isLedgeGrabbing = false;
    
    yield return new WaitForSeconds(0.2f); 

    float direction = facingRight ? 1 : -1;
    Vector2 targetPos = new Vector2(transform.position.x + (ledgeClimbOffset.x * direction), transform.position.y + ledgeClimbOffset.y);
    transform.position = targetPos;
    
    rb.gravityScale = defaultGravity;
    rb.linearVelocity = Vector2.zero;
}

private void SetCrouch(bool state)
{
    isCrouching = state;
    if (state)
    {
        col.size = new Vector2(originalColliderSize.x, originalColliderSize.y * crouchHeightMultiplier);
        float offsetReduction = (originalColliderSize.y - col.size.y) / 2f;
        col.offset = new Vector2(originalColliderOffset.x, originalColliderOffset.y - offsetReduction);
    }
    else
    {
        col.size = originalColliderSize;
        col.offset = originalColliderOffset;
        transform.position += new Vector3(0, uncrouchJumpLeap, 0);
    }
}

private void UpdateAnimations()
{
    if (anim == null) return;

    anim.SetFloat("Speed", Mathf.Abs(moveInput.x));
    anim.SetFloat("vSpeed", rb.linearVelocity.y);
    anim.SetBool("IsGrounded", isGrounded);
    anim.SetBool("IsCrouching", isCrouching);
    anim.SetBool("IsRunning", isRunning);
    anim.SetBool("IsSliding", isSliding);
    anim.SetBool("IsWallSliding", isWallSliding);
    anim.SetBool("IsClimbing", isClimbing);
    anim.SetBool("IsLedgeGrabbing", isLedgeGrabbing);
    
    if (isClimbing)
    {
        anim.SetFloat("ClimbSpeed", Mathf.Abs(rb.linearVelocity.y));
    }
}

private bool CanMove()
{
    return PlayerControlManager.Instance == null || PlayerControlManager.Instance.CanMove;
}

private void FixedUpdate()
{
    if (isGrappling)
    {
        UpdateGrappleMovement();
    }
    else if (isLedgeGrabbing)
    {
        rb.linearVelocity = Vector2.zero;
    }
    else if (isClimbing)
    {
        rb.gravityScale = 0f;
        float inputY = 0f;
        if (Input.GetKey(KeyCode.W)) inputY = 1f;
        if (Input.GetKey(KeyCode.S)) inputY = -1f;
        rb.linearVelocity = new Vector2(0, inputY * climbSpeed);
    }
    else if (isSliding)
    {
        rb.gravityScale = defaultGravity;
    }
    else if (isGliding)
    {
        rb.gravityScale = defaultGravity;
        float targetX = CanMove() ? moveInput.x * moveSpeed : 0f;
        float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetX,
            (Mathf.Abs(targetX) > 0.01f ? acceleration : deceleration) * Time.fixedDeltaTime);

        float newY = Mathf.Max(rb.linearVelocity.y, glideFallSpeed);
        rb.linearVelocity = new Vector2(newX, newY);
    }
    else if (!isWallSliding)
    {
        rb.gravityScale = defaultGravity;
        float speedMod = 1f;
        if (isRunning) speedMod = runSpeedMultiplier;
        else if (isCrouching) speedMod = crouchSpeedMultiplier;
        if (playerCombat != null && playerCombat.isBlocking) speedMod *= 0.5f;

        float currentMoveSpeed = moveSpeed * speedMod;
        float targetX = CanMove() ? moveInput.x * currentMoveSpeed : 0f;
        
        float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetX,
            (Mathf.Abs(targetX) > 0.01f ? acceleration : deceleration) * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);
    }
    else
    {
        rb.gravityScale = defaultGravity;
        if (rb.linearVelocity.y < -wallSlideSpeed)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -wallSlideSpeed);
    }
}

private IEnumerator DashRoutine()
{
    canDash = false;
    isDashing = true;
    if (anim != null) anim.SetTrigger("Dash");

    Vector2 dir = moveInput.x != 0 ? new Vector2(moveInput.x, 0) : (facingRight ? Vector2.right : Vector2.left);
    if (Input.GetKey(KeyCode.W)) dir.y = 1;
    dir.Normalize();

    rb.linearVelocity = Vector2.zero;
    rb.AddForce(dir * dashPower, ForceMode2D.Impulse);

    if (dashSounds != null && dashSounds.Count > 0)
        Play3DSoundAtPoint(dashSounds[Random.Range(0, dashSounds.Count)], transform.position, dashSoundVolume);

    if (airDashEffectPrefab) Instantiate(airDashEffectPrefab, transform.position, Quaternion.identity);
    if (dashGhostPrefab) Instantiate(dashGhostPrefab, transform.position, Quaternion.identity);

    yield return new WaitForSeconds(dashCooldown);
    isDashing = false;
    canDash = true;
}

private IEnumerator SlideRoutine()
{
    isSliding = true;
    canDash = false;
    
    float direction = moveInput.x != 0 ? Mathf.Sign(moveInput.x) : (facingRight ? 1f : -1f);
    rb.linearVelocity = new Vector2(direction * slidePower, rb.linearVelocity.y);

    if (groundDashEffectPrefab) Instantiate(groundDashEffectPrefab, transform.position, Quaternion.identity);
    if (dashGhostPrefab) Instantiate(dashGhostPrefab, transform.position, Quaternion.identity);

    yield return new WaitForSeconds(slideDuration);
    
    isSliding = false;
    yield return new WaitForSeconds(dashCooldown);
    canDash = true;
}

private void TryStartGrapple()
{
    GameObject closestNode = null;
    float closestDist = grappleRange + 1f;
    Collider2D[] nodes = Physics2D.OverlapCircleAll(transform.position, grappleRange, grappleLayer);

    foreach (Collider2D nodeCollider in nodes)
    {
        if (disabledGrappleNodes.Contains(nodeCollider.gameObject)) continue;
        Vector2 dirToNode = (nodeCollider.transform.position - transform.position);
        float dist = dirToNode.magnitude;
        if (dist < closestDist)
        {
            RaycastHit2D hit = Physics2D.Raycast(transform.position, dirToNode.normalized, dist, groundLayer);
            if (hit.collider == null)
            {
                closestDist = dist;
                closestNode = nodeCollider.gameObject;
            }
        }
    }

    if (closestNode != null)
    {
        grapplePoint = closestNode.transform.position;
        currentStamina -= grappleStaminaCost;
        isGrappling = true;
        grappleStartTime = Time.time;
        rb.gravityScale = 0f;
        grappleLine.positionCount = 2;
        grappleLine.SetPosition(0, transform.position);
        grappleLine.SetPosition(1, grapplePoint);
        Play3DSoundAtPoint(grappleStartSound, transform.position, grappleSoundVolume);
    }
}

private void UpdateGrappleMovement()
{
    float t = (Time.time - grappleStartTime) / grappleAccelerationTime;
    float accelFactor = grappleAccelerationCurve.Evaluate(Mathf.Clamp01(t));
    Vector2 toPoint = grapplePoint - (Vector2)transform.position;
    if (toPoint.magnitude < 0.5f) { StopGrapple(); return; }
    Vector2 targetVel = toPoint.normalized * grappleSpeed;
    rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, targetVel, accelFactor * Time.fixedDeltaTime);
    grappleLine.SetPosition(0, transform.position);
    grappleLine.SetPosition(1, grapplePoint);
}

private void StopGrapple()
{
    rb.gravityScale = defaultGravity;
    isGrappling = false;
    grappleLine.positionCount = 0;
    Play3DSoundAtPoint(grappleEndSound, transform.position, grappleSoundVolume);
}

public void NotifyGrappleNodeHit(GameObject node)
{
    Light2D nodeLight = node.GetComponentInChildren<Light2D>();
    if (nodeLight != null) nodeLight.enabled = false;
    if (!disabledGrappleNodes.Contains(node)) StartCoroutine(DisableNodeTemporarily(node, 1.5f));
}

private IEnumerator DisableNodeTemporarily(GameObject node, float duration)
{
    disabledGrappleNodes.Add(node);
    yield return new WaitForSeconds(duration);
    disabledGrappleNodes.Remove(node);
    Light2D nodeLight = node.GetComponentInChildren<Light2D>();
    if (nodeLight != null) nodeLight.enabled = true;
}

private void Jump(bool grounded)
{
    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
    if (grounded && groundJumpEffectPrefab) Instantiate(groundJumpEffectPrefab, feetCheck.position, Quaternion.identity);
    else if (!grounded && airJumpEffectPrefab) Instantiate(airJumpEffectPrefab, feetCheck.position, Quaternion.identity);
}

private void WallJump()
{
    wallJumpFacingLockTimer = 0.7f;
    Flip();
    rb.linearVelocity = new Vector2((facingRight ? 1 : -1) * wallJumpForceX, wallJumpForceY);
    TriggerShake(0.25f);
}

public void ResetAirActions() { airJumpsRemaining = maxAirJumps; airDashesRemaining = maxAirDashes; }
public void BoostAndRestore() { currentStamina = Mathf.Min(currentStamina + 30f, maxStamina); }

private void StartGlide()
{
    isGliding = true;
    if (activeGlideVFX == null && glideVFXPrefab) activeGlideVFX = Instantiate(glideVFXPrefab, transform.position, Quaternion.identity, transform);
    ChangeFollowYOffsetSmooth(0f, 0.3f);
}

private void StopGlide()
{
    if (!isGliding) return;
    isGliding = false;
    if (activeGlideVFX) Destroy(activeGlideVFX);
    ChangeFollowYOffsetSmooth(defaultFollowOffset.y, 0.3f);
}

private void ChangeFollowYOffsetSmooth(float targetY, float duration)
{
    if (cinemachineFollow == null) return;
    if (offsetRoutine != null) StopCoroutine(offsetRoutine);
    offsetRoutine = StartCoroutine(SmoothFollowYOffsetRoutine(targetY, duration));
}

private IEnumerator SmoothFollowYOffsetRoutine(float targetY, float duration)
{
    float startY = cinemachineFollow.FollowOffset.y;
    float t = 0f;
    while (t < duration)
    {
        t += Time.deltaTime;
        cinemachineFollow.FollowOffset = new Vector3(cinemachineFollow.FollowOffset.x, Mathf.Lerp(startY, targetY, t/duration), cinemachineFollow.FollowOffset.z);
        yield return null;
    }
}

private void HandleGlideUI()
{
    if (staminaFillImage != null)
    {
        float percent = currentStamina / maxStamina;
        staminaFillImage.fillAmount = percent * maxFillAmount;
    }
    float targetAlpha = (currentStamina < maxStamina || isGliding || isRunning) ? 1f : 0f;
    if (staminaBarGroup != null) staminaBarGroup.alpha = Mathf.MoveTowards(staminaBarGroup.alpha, targetAlpha, fadeSpeed * Time.deltaTime);
}

private void FaceMouse()
{
    Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
    if (mouseWorld.x > transform.position.x && !facingRight) Flip();
    else if (mouseWorld.x < transform.position.x && facingRight) Flip();
}

private void Flip()
{
    facingRight = !facingRight;
    transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
}

private void TriggerShake(float scale) { if (impulseSource != null) impulseSource.GenerateImpulse(scale); }

private void OnDrawGizmosSelected()
{
    if (feetCheck != null) Gizmos.DrawWireSphere(feetCheck.position, checkRadius);
    if (wallCheck != null) Gizmos.DrawWireSphere(wallCheck.position, checkRadius);
    if (ledgeCheck != null) { Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(ledgeCheck.position, ledgeGrabDetectionRadius); }
    if (ceilingCheck != null) { Gizmos.color = Color.red; Gizmos.DrawWireSphere(ceilingCheck.position, checkRadius); }
}

private void Play3DSoundAtPoint(AudioClip clip, Vector3 position, float volume, float maxDistance = 50f)
{
    if (clip == null) return;
    GameObject tempGO = new GameObject("TempAudio");
    tempGO.transform.position = position;
    AudioSource aSource = tempGO.AddComponent<AudioSource>();
    aSource.clip = clip; aSource.volume = volume; aSource.spatialBlend = 1f; aSource.maxDistance = maxDistance;
    aSource.Play();
    Destroy(tempGO, clip.length);
}

private void OnTriggerEnter2D(Collider2D collision)
{
    if (((1 << collision.gameObject.layer) & grappleLayer) != 0)
    {
        NotifyGrappleNodeHit(collision.gameObject);
        if (isGrappling) StopGrapple();
    }
}
}