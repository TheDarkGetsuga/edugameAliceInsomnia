using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class Campfire : MonoBehaviour
{
    [Header("Identity")]
    public string campfireId;

    [Header("UI References")]
    [SerializeField] private GameObject saveConfirmCanvas;
    [SerializeField] private Image confirmButtonImage;
    [SerializeField] private Image cancelButtonImage;

    [Header("Confirm Button Sprites")]
    public Sprite confirmNormal;
    public Sprite confirmHover;
    public Sprite confirmPressed;

    [Header("Cancel Button Sprites")]
    public Sprite cancelNormal;
    public Sprite cancelHover;
    public Sprite cancelPressed;

    private GameManager gameManager;
    private bool isPlayerInside = false;

    private void Awake()
    {
        gameManager = FindFirstObjectByType<GameManager>();
        
        if (saveConfirmCanvas != null)
            saveConfirmCanvas.SetActive(false);

        // Set initial sprites
        if (confirmButtonImage) confirmButtonImage.sprite = confirmNormal;
        if (cancelButtonImage) cancelButtonImage.sprite = cancelNormal;
    }

    private void Update()
    {
        if (!isPlayerInside || saveConfirmCanvas == null || !saveConfirmCanvas.activeSelf) return;

        // Pass the specific sprite sets for each button
        HandleButtonInteraction(confirmButtonImage, confirmNormal, confirmHover, confirmPressed, OnConfirmSave);
        HandleButtonInteraction(cancelButtonImage, cancelNormal, cancelHover, cancelPressed, CloseUI);
    }

    private void HandleButtonInteraction(Image btnImg, Sprite normal, Sprite hover, Sprite pressed, System.Action onClickAction)
    {
        if (btnImg == null) return;

        // Manual Rect check to see if mouse is over the image
        bool isHovering = RectTransformUtility.RectangleContainsScreenPoint(
            btnImg.rectTransform, Input.mousePosition, null);

        if (isHovering)
        {
            if (Input.GetMouseButton(0)) // Left Click Held
            {
                btnImg.sprite = pressed;
            }
            else if (Input.GetMouseButtonUp(0)) // Left Click Released
            {
                btnImg.sprite = hover;
                onClickAction.Invoke();
            }
            else // Just Hovering
            {
                btnImg.sprite = hover;
            }
        }
        else
        {
            btnImg.sprite = normal;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerInside = true;
            OpenUI();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerInside = false;
            CloseUI(); // Closes without saving if they walk away
        }
    }

    private void OpenUI()
    {
        if (saveConfirmCanvas != null)
        {
            saveConfirmCanvas.SetActive(true);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    private void OnConfirmSave()
    {
        if (gameManager != null)
        {
            gameManager.SaveGameAtCampfire(SceneManager.GetActiveScene().name, campfireId);
            Debug.Log($"<color=cyan>Game Saved at {campfireId}!</color>");
        }
        CloseUI();
    }

    private void CloseUI()
    {
        if (saveConfirmCanvas != null)
            saveConfirmCanvas.SetActive(false);
        
        // Optional: Hide cursor again if your game doesn't use it during gameplay
        // Cursor.visible = false;
    }

    private void OnValidate()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        if (string.IsNullOrEmpty(campfireId))
            campfireId = "Campfire_" + System.Guid.NewGuid().ToString().Substring(0, 5);
    }
}