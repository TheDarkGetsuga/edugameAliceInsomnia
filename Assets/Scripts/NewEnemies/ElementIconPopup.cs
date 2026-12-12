using UnityEngine;

public class ElementIconPopup : MonoBehaviour
{
    [Header("Component References")]
    [Tooltip("Assign the SpriteRenderer component of this prefab here.")]
    [SerializeField] private SpriteRenderer iconRenderer;

    [Header("Animation Settings")]
    [SerializeField] private float lifetime = 1f;
    [SerializeField] private float scaleMultiplier = 1.5f;

    private Vector3 initialScale;
    private Color iconColor;
    private float timer;

    public void Setup(Sprite elementSprite)
    {
        if (iconRenderer == null) iconRenderer = GetComponentInChildren<SpriteRenderer>();

        iconRenderer.sprite = elementSprite;
        initialScale = transform.localScale;
        
        iconColor = iconRenderer.color;
        iconColor.a = 0.8f; 
        iconRenderer.color = iconColor;
        
        timer = 0f;
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float progress = timer / lifetime;

        if (progress <= 1f)
        {
            transform.localScale = Vector3.Lerp(initialScale, initialScale * scaleMultiplier, progress);

            iconColor.a = Mathf.Lerp(0.8f, 0f, progress);
            iconRenderer.color = iconColor;
        }
        else
        {
            Destroy(gameObject);
        }
    }
}