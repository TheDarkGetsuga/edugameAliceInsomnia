using UnityEngine;
using Unity.Cinemachine;

[RequireComponent(typeof(PolygonCollider2D))]
public class CameraVolume2D : MonoBehaviour
{
    [Header("Target Camera")]
    [SerializeField] private CinemachineCamera cinemachineCamera;

    [Header("Trigger Settings")]
    [SerializeField] private string playerTag = "Player";

    [Header("Override Toggles")]
    [SerializeField] private bool overrideZoom = true;
    [SerializeField] private bool overrideFollowOffsetX = false;
    [SerializeField] private bool overrideFollowOffsetY = true;
    [SerializeField] private bool overrideTrackingTarget = false;

    [Header("Target Values")]
    [SerializeField] private float targetOrthographicSize = 10f;
    [SerializeField] private float targetFollowOffsetX = 0f;
    [SerializeField] private float targetFollowOffsetY = 4f;

    [Header("Lock Camera Position")]
    [SerializeField] private bool lockCameraX = false;
    [SerializeField] private bool lockCameraY = false;

    [Header("Transition")]
    [SerializeField] private float smoothTime = 0.5f;

    private float orthoVelocity;
    private float offsetXVelocity;
    private float offsetYVelocity;

    private bool playerInside;

    private CinemachineFollow followComponent;
    private Transform playerTransform;

    private float baseOrthoSize;
    private float baseFollowOffsetX;
    private float baseFollowOffsetY;

    private void Awake()
    {
        if (!cinemachineCamera)
        {
            Debug.LogError("CinemachineCamera not assigned!");
            enabled = false;
            return;
        }

        followComponent = cinemachineCamera.GetComponent<CinemachineFollow>();

        if (!followComponent)
        {
            Debug.LogError("CinemachineFollow component missing on camera!");
            enabled = false;
            return;
        }

        GetComponent<PolygonCollider2D>().isTrigger = true;
    }

    private void Start()
    {
        // Capture true base values once at scene start
        baseOrthoSize = cinemachineCamera.Lens.OrthographicSize;

        Vector3 baseOffset = followComponent.FollowOffset;
        baseFollowOffsetX = baseOffset.x;
        baseFollowOffsetY = baseOffset.y;

        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj)
            playerTransform = playerObj.transform;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag)) return;

        playerInside = true;

        if (overrideTrackingTarget)
        {
            cinemachineCamera.Follow = transform;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag)) return;

        playerInside = false;

        if (overrideTrackingTarget && playerTransform != null)
        {
            cinemachineCamera.Follow = playerTransform;
        }
    }

    private void LateUpdate()
    {
        if (!cinemachineCamera || !followComponent) return;

        float currentOrtho = cinemachineCamera.Lens.OrthographicSize;
        Vector3 currentOffset = followComponent.FollowOffset;

        float targetOrtho = currentOrtho;
        float targetOffsetX = currentOffset.x;
        float targetOffsetY = currentOffset.y;

        if (overrideZoom)
            targetOrtho = playerInside ? targetOrthographicSize : baseOrthoSize;

        if (overrideFollowOffsetX)
            targetOffsetX = playerInside ? targetFollowOffsetX : baseFollowOffsetX;

        if (overrideFollowOffsetY)
            targetOffsetY = playerInside ? targetFollowOffsetY : baseFollowOffsetY;

        float newOrtho = Mathf.SmoothDamp(currentOrtho, targetOrtho, ref orthoVelocity, smoothTime);
        
        // Apply locked positions directly - locks camera to follow player's transform on that axis
        float newOffsetX;
        if (playerInside && lockCameraX && !overrideTrackingTarget)
        {
            newOffsetX = 0f; // Lock to player's X position
            offsetXVelocity = 0f; // Reset velocity to prevent momentum
        }
        else
            newOffsetX = Mathf.SmoothDamp(currentOffset.x, targetOffsetX, ref offsetXVelocity, smoothTime);

        float newOffsetY;
        if (playerInside && lockCameraY && !overrideTrackingTarget)
        {
            newOffsetY = 0f; // Lock to player's Y position
            offsetYVelocity = 0f; // Reset velocity to prevent momentum
        }
        else
            newOffsetY = Mathf.SmoothDamp(currentOffset.y, targetOffsetY, ref offsetYVelocity, smoothTime);

        if (overrideZoom)
            cinemachineCamera.Lens.OrthographicSize = newOrtho;

        Vector3 newOffset = currentOffset;

        if (overrideFollowOffsetX || (playerInside && lockCameraX))
            newOffset.x = newOffsetX;

        if (overrideFollowOffsetY || (playerInside && lockCameraY))
            newOffset.y = newOffsetY;

        followComponent.FollowOffset = newOffset;
    }
}