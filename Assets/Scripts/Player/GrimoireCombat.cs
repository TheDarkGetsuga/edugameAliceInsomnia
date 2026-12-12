using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class GrimoireCombat : MonoBehaviour
{
    [System.Serializable]
    public class GrimoireData
    {
        public string grimoireName;
        public Sprite grimoireSprite;

        [Header("Main Attack (Key 2)")]
        public string mainAttackName;
        public float mainAttackDamage;
        public float mainAttackLogosCost;
        public GameObject mainAttackPrefab;
        public bool mainIsContinuous;
        public float mainContinuousCooldown = 0.2f;

        [Header("Special Attack (Key 3)")]
        public string specialAttackName;
        public float specialAttackLogosCost;
        public GameObject specialAttackPrefab;
        public bool specialIsContinuous;
        public float specialContinuousCooldown = 0.5f;
    }

    [Header("Logos Stats")]
    public float MaxLogos = 100f;
    public float Logos = 0f;

    [Header("Library")]
    public List<GrimoireData> unlockedGrimoires = new List<GrimoireData>();
    [SerializeField] private int currentGrimoireIndex = 0;

    [Header("References")]
    [SerializeField] private SpriteRenderer grimoireRenderer;
    
    [Header("Key 1: Logos Surge Default")]
    [SerializeField] private GameObject logosSurgePrefab;
    [SerializeField] private float logosSurgeCooldown = 0.2f;

    private bool isLogosSurgeActive = false;
    private Coroutine logosSurgeCoroutine;
    
    private Coroutine mainAttackCoroutine;
    private Coroutine specialAttackCoroutine;

    private void Start()
    {
        UpdateGrimoireVisuals();
    }

    private void Update()
    {
        HandleSwitching();
        HandleInput();
    }

    private void HandleSwitching()
    {
        if (unlockedGrimoires.Count <= 1) return;

        int previousIndex = currentGrimoireIndex;

        if (Input.GetKeyDown(KeyCode.E))
        {
            currentGrimoireIndex = (currentGrimoireIndex + 1) % unlockedGrimoires.Count;
        }
        else if (Input.GetKeyDown(KeyCode.Q))
        {
            currentGrimoireIndex--;
            if (currentGrimoireIndex < 0) currentGrimoireIndex = unlockedGrimoires.Count - 1;
        }

        if (previousIndex != currentGrimoireIndex)
        {
            // Stop any ongoing attacks when switching weapons
            StopAllAttacks();
            UpdateGrimoireVisuals();
        }
    }

    private void UpdateGrimoireVisuals()
    {
        if (unlockedGrimoires.Count > 0 && grimoireRenderer != null)
        {
            grimoireRenderer.sprite = unlockedGrimoires[currentGrimoireIndex].grimoireSprite;
            Debug.Log("Switched to: " + unlockedGrimoires[currentGrimoireIndex].grimoireName);
        }
    }

    private void HandleInput()
    {
        // KEY 1: Default Logos Surge (Held)
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            isLogosSurgeActive = true;
            logosSurgeCoroutine = StartCoroutine(LogosSurgeRoutine());
        }
        if (Input.GetKeyUp(KeyCode.Alpha1))
        {
            isLogosSurgeActive = false;
            if (logosSurgeCoroutine != null) StopCoroutine(logosSurgeCoroutine);
        }

        // KEY 2: Main Attack
        if (Input.GetKeyDown(KeyCode.Alpha2)) AttemptAttack(true);
        if (Input.GetKeyUp(KeyCode.Alpha2)) StopSpecificAttack(true);

        // KEY 3: Special Attack
        if (Input.GetKeyDown(KeyCode.Alpha3)) AttemptAttack(false);
        if (Input.GetKeyUp(KeyCode.Alpha3)) StopSpecificAttack(false);
    }

    private void AttemptAttack(bool isMain)
    {
        if (unlockedGrimoires.Count == 0) return;

        GrimoireData data = unlockedGrimoires[currentGrimoireIndex];
        bool isContinuous = isMain ? data.mainIsContinuous : data.specialIsContinuous;
        float cost = isMain ? data.mainAttackLogosCost : data.specialAttackLogosCost;

        if (isContinuous)
        {
            // Start continuous fire coroutine
            if (isMain) 
            {
                if (mainAttackCoroutine != null) StopCoroutine(mainAttackCoroutine);
                mainAttackCoroutine = StartCoroutine(ContinuousAttackRoutine(data, true));
            }
            else 
            {
                if (specialAttackCoroutine != null) StopCoroutine(specialAttackCoroutine);
                specialAttackCoroutine = StartCoroutine(ContinuousAttackRoutine(data, false));
            }
        }
        else
        {
            // Single shot logic
            if (Logos >= cost)
            {
                Logos -= cost;
                if (isMain) StartCoroutine(MainAttackRoutine(data));
                else StartCoroutine(SpecialAttackRoutine(data));
            }
            else
            {
                Debug.Log("Not enough Logos!");
            }
        }
    }

    private void StopSpecificAttack(bool isMain)
    {
        if (isMain && mainAttackCoroutine != null) StopCoroutine(mainAttackCoroutine);
        if (!isMain && specialAttackCoroutine != null) StopCoroutine(specialAttackCoroutine);
    }

    private void StopAllAttacks()
    {
        isLogosSurgeActive = false;
        if (logosSurgeCoroutine != null) StopCoroutine(logosSurgeCoroutine);
        if (mainAttackCoroutine != null) StopCoroutine(mainAttackCoroutine);
        if (specialAttackCoroutine != null) StopCoroutine(specialAttackCoroutine);
    }

    // --- ATTACK COROUTINES ---

    private IEnumerator LogosSurgeRoutine()
    {
        while (isLogosSurgeActive)
        {
            if (logosSurgePrefab != null)
            {
                Instantiate(logosSurgePrefab, transform.position, transform.rotation);
            }
            yield return new WaitForSeconds(logosSurgeCooldown);
        }
    }

    private IEnumerator ContinuousAttackRoutine(GrimoireData data, bool isMain)
    {
        float cost = isMain ? data.mainAttackLogosCost : data.specialAttackLogosCost;
        float cooldown = isMain ? data.mainContinuousCooldown : data.specialContinuousCooldown;
        GameObject prefab = isMain ? data.mainAttackPrefab : data.specialAttackPrefab;
        string atkName = isMain ? data.mainAttackName : data.specialAttackName;

        Debug.Log("Executing Continuous Attack: " + atkName);

        while (true)
        {
            if (Logos >= cost)
            {
                Logos -= cost;
                if (prefab != null) Instantiate(prefab, transform.position, transform.rotation);
            }
            else
            {
                Debug.Log("Not enough Logos for continuous attack!");
                break; // Auto-stop if out of ammo
            }
            yield return new WaitForSeconds(cooldown);
        }
    }
    private IEnumerator MainAttackRoutine(GrimoireData data)
    {
        Debug.Log("Executing Main Attack: " + data.mainAttackName);
        if (data.mainAttackPrefab != null)
        {
            Instantiate(data.mainAttackPrefab, transform.position, transform.rotation);
        }
        yield return null;
    }
    private IEnumerator SpecialAttackRoutine(GrimoireData data)
    {
        Debug.Log("Executing Special Attack: " + data.specialAttackName);
        if (data.specialAttackPrefab != null)
        {
            Instantiate(data.specialAttackPrefab, transform.position, transform.rotation);
        }
        yield return null;
    }
    public void AddLogos(float amount)
    {
        Logos = Mathf.Clamp(Logos + amount, 0, MaxLogos);
    }
}