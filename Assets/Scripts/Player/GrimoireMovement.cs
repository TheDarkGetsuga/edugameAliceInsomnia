using UnityEngine;
using UnityEngine.Rendering.Universal; // Required for Light2D

public class GrimoireMovement : MonoBehaviour
{
    [Header("Targeting")]
    public Transform playerTarget;
    public Vector3 followOffset = new Vector3(-1.5f, 1.5f, 0f);
    
    [Header("Movement Settings")]
    public float smoothTime = 0.3f;
    public float avoidanceRadius = 0.5f;
    public LayerMask groundLayer;

    [Header("Bobbing")]
    public float bobSpeed = 3f;
    public float bobHeight = 0.2f;

    [Header("Dynamic Lighting")]
    [Tooltip("The Light2D attached to the Grimoire.")]
    public Light2D grimoireLight;
    [Tooltip("The intensity threshold to turn the light on.")]
    public float lightThreshold = 0.5f;

    private Vector3 _velocity = Vector3.zero;
    private float _currentSideSign;
    private Light2D _globalLight;

    private void Start()
    {
        // 1. Setup initial target and detach
        if (playerTarget == null && transform.parent != null)
            playerTarget = transform.parent;

        if (playerTarget != null)
        {
            transform.SetParent(null);
            _currentSideSign = Mathf.Sign(followOffset.x);
        }

        // 2. Setup Lighting
        // If grimoireLight isn't assigned, try to find it in children
        if (grimoireLight == null)
            grimoireLight = GetComponentInChildren<Light2D>();

        if (grimoireLight != null)
            grimoireLight.enabled = false;

        // Find the Global Light 2D in the scene
        FindGlobalLight();
    }

    private void LateUpdate()
    {
        if (playerTarget == null) return;

        // Handle Movement and Avoidance
        HandleMovement();

        // Handle Light Logic
        HandleDynamicLighting();
    }

    private void HandleMovement()
    {
        Vector3 targetPos = CalculateBestPosition();

        // Add the floating bob effect
        float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        targetPos.y += bob;

        // Smoothly move to the calculated safe position
        transform.position = Vector3.SmoothDamp(
            transform.position, 
            targetPos, 
            ref _velocity, 
            smoothTime
        );
    }

    private void HandleDynamicLighting()
    {
        if (grimoireLight == null) return;

        // If we don't have a global light reference, try to find it again
        if (_globalLight == null) FindGlobalLight();

        if (_globalLight != null)
        {
            // Enable the light only if global intensity is below the threshold
            grimoireLight.enabled = _globalLight.intensity < lightThreshold;
        }
    }

    private void FindGlobalLight()
    {
        Light2D[] allLights = FindObjectsByType<Light2D>(FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l.lightType == Light2D.LightType.Global)
            {
                _globalLight = l;
                break;
            }
        }
    }

    private Vector3 CalculateBestPosition()
    {
        Vector3 preferredPoint = playerTarget.position + new Vector3(followOffset.x * _currentSideSign, followOffset.y, 0);
        bool sideBlocked = Physics2D.OverlapCircle(preferredPoint, avoidanceRadius, groundLayer);

        if (sideBlocked)
        {
            float oppositeSideSign = -_currentSideSign;
            Vector3 oppositePoint = playerTarget.position + new Vector3(followOffset.x * oppositeSideSign, followOffset.y, 0);
            bool oppositeBlocked = Physics2D.OverlapCircle(oppositePoint, avoidanceRadius, groundLayer);

            if (!oppositeBlocked) _currentSideSign = oppositeSideSign;
        }

        Vector3 finalOffset = new Vector3(followOffset.x * _currentSideSign, followOffset.y, 0);
        Vector3 direction = finalOffset.normalized;
        float distance = finalOffset.magnitude;

        RaycastHit2D hit = Physics2D.CircleCast(playerTarget.position, avoidanceRadius, direction, distance, groundLayer);

        if (hit.collider != null)
        {
            return playerTarget.position + (direction * Mathf.Max(0.2f, hit.distance));
        }

        return playerTarget.position + finalOffset;
    }

    private void OnDrawGizmosSelected()
    {
        if (playerTarget == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, avoidanceRadius);
    }
}