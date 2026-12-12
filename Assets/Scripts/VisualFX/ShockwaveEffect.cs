using UnityEngine;

public class ShockwaveEffect : MonoBehaviour
{
    public float duration = 1f;
    public float maxScale = 3f;
    public SpriteRenderer spriteRenderer;

    private float timer = 0f;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float progress = timer / duration;
        float scale = Mathf.Lerp(0f, maxScale, progress);
        transform.localScale = new Vector3(scale, scale, 1f);
        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = Mathf.Lerp(1f, 0f, progress);
            spriteRenderer.color = c;
        }
        if (timer >= duration)
            Destroy(gameObject);
    }
}
