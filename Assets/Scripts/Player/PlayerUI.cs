using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    [Header("Hierarchy References")]
    [Tooltip("Assign the Canvas component that should be toggled.")]
    public Canvas uiCanvas; 

    [Header("Player References")]
    public PlayerHealth playerHealth;
    public GrimoireCombat grimoireCombat;
    
    [Header("UI Settings")]
    [SerializeField] private float visibleDuration = 5f;
    [Tooltip("How much a value must change to trigger the UI (e.g., 0.1 health).")]
    [SerializeField] private float changeThreshold = 0.1f;

    [Header("UI Bar Images")]
    public Image healthBar;
    public Image corruptionBar;
    public Image armorBar;
    public Image logosBar;
    public Image logosOutlineBar;

    // The "Baseline" is the value the player had the last time the UI was hidden.
    private float baseHealth;
    private float baseCorruption;
    private float baseArmor;
    private float baseLogos;
    
    private float visibilityTimer;
    private Vector3 initialLocalScale;

    private void Start()
    {
        // If not assigned in inspector, try to find it on this object
        if (uiCanvas == null) uiCanvas = GetComponent<Canvas>();

        initialLocalScale = transform.localScale;

        // Set initial baselines
        if (playerHealth != null)
        {
            baseHealth = playerHealth.CurrentHealth;
            baseCorruption = playerHealth.AbyssalCorruption;
            baseArmor = playerHealth.CurrentShield;
        }
        baseLogos = 0f;

        // Ensure we start with the UI hidden but the Script running
        if (uiCanvas != null) uiCanvas.enabled = false;
        visibilityTimer = 0;
    }

    private void Update()
    {
        if (playerHealth == null) return;

        // 1. Get current values
        float curHealth = playerHealth.CurrentHealth;
        float curCorruption = playerHealth.AbyssalCorruption;
        float curArmor = (float)playerHealth.CurrentShield;
        float curLogos = GetLogosValue();

        // 2. Check if any value has significantly changed from baseline
        bool hasChanged = Mathf.Abs(curHealth - baseHealth) > changeThreshold ||
                          Mathf.Abs(curCorruption - baseCorruption) > changeThreshold ||
                          Mathf.Abs(curArmor - baseArmor) > changeThreshold ||
                          Mathf.Abs(curLogos - baseLogos) > changeThreshold;

        if (hasChanged)
        {
            // Show the UI and reset the timer
            visibilityTimer = visibleDuration;
            if (uiCanvas != null && !uiCanvas.enabled) uiCanvas.enabled = true;

            // Update baselines to current values so we track the NEXT change
            baseHealth = curHealth;
            baseCorruption = curCorruption;
            baseArmor = curArmor;
            baseLogos = curLogos;
        }

        // 3. Update visuals and handle timer only if the Canvas is visible
        if (uiCanvas != null && uiCanvas.enabled)
        {
            UpdateVisuals(curHealth, curCorruption, curArmor, curLogos);
            HandleTimer();
        }
    }

    private void LateUpdate()
    {
        FixScaleFlip();
    }

    private void UpdateVisuals(float h, float c, float a, float l)
    {
        // Health & Corruption
        float effectiveMaxHealth = Mathf.Max(1, playerHealth.MaxHealth - playerHealth.AbyssalCorruption);
        if (healthBar != null) healthBar.fillAmount = Mathf.Clamp01(h / effectiveMaxHealth);
        if (corruptionBar != null) corruptionBar.fillAmount = Mathf.Clamp01(c / playerHealth.MaxHealth);

        // Armor
        if (armorBar != null) armorBar.fillAmount = Mathf.Clamp01(a / (float)playerHealth.MaxShield);

        // Logos Split
        float maxLogos = 100f; // Adjust this if your max logos is different
        float halfMax = maxLogos / 2f;
        
        if (logosBar != null)
            logosBar.fillAmount = Mathf.InverseLerp(0, halfMax, l);
        
        if (logosOutlineBar != null)
            logosOutlineBar.fillAmount = Mathf.InverseLerp(halfMax, maxLogos, l);
    }

    private void HandleTimer()
    {
        if (visibilityTimer > 0)
        {
            visibilityTimer -= Time.deltaTime;
            
            if (visibilityTimer <= 0)
            {
                if (uiCanvas != null) uiCanvas.enabled = false;
                
                // Final sync to prevent the UI from popping back up instantly
                baseHealth = playerHealth.CurrentHealth;
                baseCorruption = playerHealth.AbyssalCorruption;
                baseArmor = (float)playerHealth.CurrentShield;
                baseLogos = GetLogosValue();
            }
        }
    }

    private float GetLogosValue()
    {
        if(grimoireCombat != null) return grimoireCombat.Logos;
        return 0f; 
    }

    private void FixScaleFlip()
    {
        if (transform.parent == null) return;
        float sign = Mathf.Sign(transform.parent.localScale.x);
        transform.localScale = new Vector3(sign * initialLocalScale.x, initialLocalScale.y, initialLocalScale.z);
    }

    public void ForceShowUI()
    {
        visibilityTimer = visibleDuration;
        if (uiCanvas != null) uiCanvas.enabled = true;
    }
}