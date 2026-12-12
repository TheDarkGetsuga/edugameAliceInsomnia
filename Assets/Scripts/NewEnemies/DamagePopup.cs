using UnityEngine;
using TMPro;

[RequireComponent(typeof(TextMeshPro))]
public class DamagePopup : MonoBehaviour
{
    private TextMeshPro textMesh;
    private float disappearTimer;
    private Color textColor;
    private Vector3 moveVector;

    [Header("Settings")]
    public float lifetime = 1f;
    public float floatSpeed = 2f;
    public float fadeSpeed = 3f;

    [Header("Scaling Settings")]
    public float startingSize = 1.5f;
    public float finalSize = 1f;
    [Tooltip("How fast it scales down and reaches full visibility")]
    public float shrinkSpeed = 10f;

    private void Awake()
    {
        textMesh = GetComponent(typeof(TextMeshPro)) as TextMeshPro;
    }

    // Existing Setup for numbers
    public void Setup(int damageAmount, bool isCrit, bool isArmor, ElementType element, bool isReaction)
    {
        textMesh.SetText(damageAmount.ToString());
        
        // Determine Color based on rules
        if (isReaction)
        {
            textColor = Color.yellow;
        }
        else if (element == ElementType.None)
        {
            textColor = isArmor ? new Color(0.8f, 0.8f, 0.8f) : Color.white; // Light Gray for shield, White for health
        }
        else
        {
            switch (element)
            {
                case ElementType.Anemo: textColor = Color.green; break; // Light Green
                case ElementType.Geo: textColor = new Color(1f, 0.6f, 0.2f); break; // Light Orange
                case ElementType.Electro: textColor = new Color(0.6f, 0f, 0.8f); break; // Purple
                case ElementType.Dendro: textColor = new Color(0f, 0.4f, 0f); break; // Darkish Green
                case ElementType.Hydro: textColor = new Color(0f, 0f, 0.5f); break; // Navy Blue
                case ElementType.Pyro: textColor = new Color(0.6f, 0f, 0f); break; // Darkish Red
                case ElementType.Cryo: textColor = Color.cyan; break; // Light Blue
                case ElementType.Logos: textColor = new Color(0f, 1f, 1f); break; // Cyan
                default: textColor = Color.white; break;
            }
        }

        // Set initial transparency (70% transparent = 0.3 alpha)
        textColor.a = 0.3f;
        textMesh.color = textColor;

        // Apply scaling: start large (double if crit)
        float spawnScale = isCrit ? startingSize * 2f : startingSize;
        transform.localScale = Vector3.one * spawnScale;

        moveVector = new Vector3(Random.Range(-0.5f, 0.5f), floatSpeed, 0f);
        disappearTimer = lifetime;
    }

    // New Setup for text-based Reactions
    public void SetupReaction(string reactionName)
    {
        textMesh.SetText(reactionName);

        // Switch case for reaction text colors - all set to white for now so you can customize them later
        switch (reactionName)
        {
            case "Vaporize":
                textColor = new Color(0.6f, 0f, 0f);
                break;
            case "Melt":
                textColor = Color.cyan;
                break;
            case "Freeze":
                textColor = Color.cyan;
                break;
            case "Sublimation":
                textColor = new Color(0.6f, 0f, 0f);
                break;
            case "Swirl":
                textColor = Color.green;
                break;
            case "Crystalize":
                textColor = new Color(1f, 0.6f, 0.2f);
                break;
            case "Overload":
                textColor = new Color(0.6f, 0f, 0.8f);
                break;
            case "Superconduct":
                textColor = new Color(0.6f, 0f, 0.8f);
                break;
            case "Electrocharged":
                textColor = new Color(0.6f, 0f, 0.8f);
                break;
            case "Burning":
                textColor = Color.red;
                break;
            case "Bloom":
                textColor = Color.green;
                break;
            case "Logos Imprint":
                textColor = new Color(0f, 1f, 1f);
                break;
            default:
                textColor = Color.white;
                break;
        }

        textColor.a = 0.3f;
        textMesh.color = textColor;

        // Apply scaling: slightly larger than normal numbers to emphasize the reaction text
        float spawnScale = startingSize * 1.5f;
        transform.localScale = Vector3.one * spawnScale;

        // Float slightly slower/higher if you want, using default logic for now
        moveVector = new Vector3(Random.Range(-0.5f, 0.5f), floatSpeed, 0f);
        disappearTimer = lifetime;
    }

    private void Update()
    {
        // 1. Move upwards and slow down
        transform.position += moveVector * Time.deltaTime;
        moveVector -= moveVector * 2f * Time.deltaTime;

        // 2. Quickly and smoothly scale down to final size
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * finalSize, Time.deltaTime * shrinkSpeed);

        // 3. Quickly transition to 0% transparency (fully visible) during the initial pop
        if (textColor.a < 1f && disappearTimer > (lifetime * 0.5f))
        {
            textColor.a = Mathf.MoveTowards(textColor.a, 1f, Time.deltaTime * shrinkSpeed);
            textMesh.color = textColor;
        }

        // 4. Stay/Float before fading away
        disappearTimer -= Time.deltaTime;
        if (disappearTimer < 0)
        {
            textColor.a -= fadeSpeed * Time.deltaTime;
            textMesh.color = textColor;
            
            if (textColor.a <= 0)
            {
                Destroy(gameObject);
            }
        }
    }
}