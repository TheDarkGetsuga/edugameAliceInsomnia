using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum ElementType { None, Anemo, Geo, Electro, Dendro, Hydro, Pyro, Cryo, Logos }

[RequireComponent(typeof(EnemyController))]
public class EnemyElementalSystem : MonoBehaviour
{
    private EnemyController enemyController;

    [Header("Current Status")]
    public ElementType currentElement = ElementType.None;
    private float elementTimer = 0f;
    private const float MAX_ELEMENT_TIME = 6f;

    [Header("Logos System")]
    public int logosStocks = 0;
    private const int MAX_LOGOS_STOCKS = 3;

    [Header("Reaction Prefabs & Settings")]
    public GameObject elementIconPopupPrefab; // NEW: Assigned in inspector for base element popups
    public GameObject[] crystalizePrefabs;
    public GameObject[] bloomPrefabs;
    public float aoeRadius = 4f;
    public GameObject damagePopupPrefab;

    [Header("UI Elements")]
    public Image element1Icon;
    public Image element2Icon;
    public Image[] logosStockIcons = new Image[3];

    [Header("Elemental Sprites")]
    public Sprite anemoSprite;
    public Sprite cryoSprite;
    public Sprite dendroSprite;
    public Sprite electroSprite;
    public Sprite geoSprite;
    public Sprite hydroSprite;
    public Sprite pyroSprite;
    public Sprite logosSprite;

    [Header("Status State Variables")]
    private bool hasTakenGeoHit = false;
    private float superconductTimer = 0f;
    private float freezeTimer = 0f;
    private float shatteredDamageStack = 0f;
    private float element2DisplayTimer = 0f;
    private string lastDisplayedReaction = "";
    private float lastReactionDisplayTime = -Mathf.Infinity;

    private void Awake()
    {
        enemyController = GetComponent<EnemyController>();
        UpdateUI(); // Initialize UI state
    }

    private void Update()
    {
        if (elementTimer > 0)
        {
            elementTimer -= Time.deltaTime;
            if (elementTimer <= 0)
            {
                ClearElement();
            }
        }

        if (superconductTimer > 0) superconductTimer -= Time.deltaTime;

        if (freezeTimer > 0)
        {
            freezeTimer -= Time.deltaTime;
            if (freezeTimer <= 0)
            {
                enemyController.EndFreeze();
            }
        }

        // Handle Element 2 Display Timer
        if (element2DisplayTimer > 0)
        {
            element2DisplayTimer -= Time.deltaTime;
            if (element2DisplayTimer <= 0)
            {
                if (element2Icon != null) element2Icon.enabled = false;
            }
        }
    }

    public void ProcessAttack(float rawDamage, ElementType attackElement, bool isCrit, Vector2 knockback, Vector3 attackerPos)
    {
        bool isReaction = false;
        float damageMultiplier = 1f;
        ElementType damageColorType = attackElement;

        // Base Elementless
        if (attackElement == ElementType.None)
        {
            if (freezeTimer > 0)
            {
                shatteredDamageStack += rawDamage;
                if (shatteredDamageStack >= 100f)
                {
                    // Shattered
                    ClearElement();
                    enemyController.EndFreeze();
                    damageMultiplier = 2f;
                    isReaction = true;
                    damageColorType = ElementType.None; // Will show as yellow reaction in UI
                    shatteredDamageStack = 0f;
                }
            }
            ApplyFinalDamage(rawDamage * damageMultiplier, damageColorType, isReaction, isCrit, knockback, attackerPos);
            UpdateUI();
            return;
        }

        // Logos Attack
        if (attackElement == ElementType.Logos)
        {
            if (currentElement != ElementType.None)
            {
                ClearElement();
                AddLogosStock();
                isReaction = true;
                ShowReactionTriggerElement(ElementType.Logos);
            }
            ApplyFinalDamage(rawDamage, ElementType.Logos, isReaction, isCrit, knockback, attackerPos);
            UpdateUI();
            return;
        }

        // Element Application & Reactions
        if (currentElement == ElementType.None || currentElement == attackElement)
        {
            // Apply or refresh element
            currentElement = attackElement;
            elementTimer = MAX_ELEMENT_TIME;
            SpawnElementIconPopup(attackElement); // Spawn the visual popup
            ApplyBaseElementEffect(attackElement, ref damageMultiplier);
        }
        else
        {
            // Potential Reaction
            isReaction = CheckAndApplyReaction(attackElement, rawDamage, ref damageMultiplier, attackerPos);
            
            // If no reaction occurred (e.g., Dendro + Cryo), replace the element
            if (!isReaction)
            {
                ClearElement();
                currentElement = attackElement;
                elementTimer = MAX_ELEMENT_TIME;
                SpawnElementIconPopup(attackElement); // Spawn the visual popup
                ApplyBaseElementEffect(attackElement, ref damageMultiplier);
            }
        }

        ApplyFinalDamage(rawDamage * damageMultiplier, damageColorType, isReaction, isCrit, knockback, attackerPos);
        UpdateUI();
    }

    private void ApplyBaseElementEffect(ElementType element, ref float damageMultiplier)
    {
        switch (element)
        {
            case ElementType.Anemo:
                enemyController.SetKnockbackResistanceModifier(-0.20f);
                break;
            case ElementType.Geo:
                if (enemyController.HasShield())
                {
                    damageMultiplier = hasTakenGeoHit ? 1.5f : 2f;
                    hasTakenGeoHit = true;
                }
                break;
            case ElementType.Electro:
                damageMultiplier = enemyController.HasShield() ? 1.5f : 3f;
                // No chain jump for base Electro application
                break;
            case ElementType.Dendro:
                enemyController.SetSpeedMultiplier(0.8f); // Slow by 20%
                if (!enemyController.HasShield()) damageMultiplier = 1.7f;
                break;
            case ElementType.Hydro:
            case ElementType.Pyro:
                damageMultiplier = 1.2f;
                break;
            case ElementType.Cryo:
                enemyController.SetSpeedMultiplier(0.65f); // Slow by 35%
                if (enemyController.HasShield()) damageMultiplier = 1.5f;
                break;
        }
    }

    private bool CheckAndApplyReaction(ElementType triggerElement, float rawDamage, ref float multiplier, Vector3 pos)
    {
        bool reacted = true;
        string reactionName = "";

        // Vaporize
        if ((currentElement == ElementType.Pyro && triggerElement == ElementType.Hydro) ||
            (currentElement == ElementType.Hydro && triggerElement == ElementType.Pyro))
        {
            multiplier = triggerElement == ElementType.Hydro ? 2.7f : 2f;
            reactionName = "Vaporize";
            ClearElement();
        }
        // Melt
        else if ((currentElement == ElementType.Pyro && triggerElement == ElementType.Cryo) ||
                 (currentElement == ElementType.Cryo && triggerElement == ElementType.Pyro))
        {
            multiplier = triggerElement == ElementType.Pyro ? 3.3f : 2f;
            reactionName = "Melt";
            ClearElement();
        }
        // Freeze
        else if ((currentElement == ElementType.Cryo && triggerElement == ElementType.Hydro) ||
                 (currentElement == ElementType.Hydro && triggerElement == ElementType.Cryo))
        {
            multiplier = 1.6f;
            freezeTimer = 3.5f;
            enemyController.StartFreeze(3.5f);
            reactionName = "Freeze";
            ClearElement();
        }
        // Sublimation (Pyro on Freeze)
        else if (freezeTimer > 0 && triggerElement == ElementType.Pyro)
        {
            multiplier = 4f;
            reactionName = "Sublimation";
            ClearElement();
            enemyController.EndFreeze();
            freezeTimer = 0;
        }
        // Swirl
        else if (triggerElement == ElementType.Anemo && IsSwirlable(currentElement))
        {
            ElementType spreadElement = currentElement;
            Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(transform.position, aoeRadius);
            foreach (var col in hitEnemies)
            {
                if (!col.CompareTag("Enemy")) continue;
                if (col.TryGetComponent(out EnemyElementalSystem es))
                    es.ForceApplyElement(spreadElement);
            }
            reactionName = "Swirl";
            ClearElement();
        }
        else if (currentElement == ElementType.Anemo && IsSwirlable(triggerElement))
        {
            ElementType spreadElement = triggerElement;
            Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(transform.position, aoeRadius);
            foreach (var col in hitEnemies)
            {
                if (!col.CompareTag("Enemy")) continue;
                if (col.TryGetComponent(out EnemyElementalSystem es))
                    es.ForceApplyElement(spreadElement);
            }
            reactionName = "Swirl";
            ClearElement();
        }
        // Crystalize
        else if (triggerElement == ElementType.Geo && IsSwirlable(currentElement) || currentElement == ElementType.Geo && IsSwirlable(triggerElement))
        {
            int spawnCount = Random.Range(3, 7);
            for (int i = 0; i < spawnCount; i++)
            {
                if (crystalizePrefabs.Length > 0)
                {
                    Instantiate(crystalizePrefabs[Random.Range(0, crystalizePrefabs.Length)], transform.position + (Vector3)Random.insideUnitCircle, Quaternion.identity);
                }
            }
            reactionName = "Crystalize";
            ClearElement();
        }
        // Overload
        else if ((currentElement == ElementType.Electro && triggerElement == ElementType.Pyro) ||
                 (currentElement == ElementType.Pyro && triggerElement == ElementType.Electro))
        {
            multiplier = 2.3f;
            Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(transform.position, aoeRadius);
            foreach (var col in hitEnemies)
            {
                if (!col.CompareTag("Enemy")) continue;
                if (col.TryGetComponent(out EnemyElementalSystem es))
                    es.ForceApplyElement(ElementType.Pyro); // Overload applies Pyro
            }
            reactionName = "Overload";
            ClearElement();
        }
        // Superconduct
        else if ((currentElement == ElementType.Electro && triggerElement == ElementType.Cryo) ||
                 (currentElement == ElementType.Cryo && triggerElement == ElementType.Electro))
        {
            Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(transform.position, aoeRadius);
            foreach (var col in hitEnemies)
            {
                if (!col.CompareTag("Enemy")) continue;
                if (col.TryGetComponent(out EnemyElementalSystem es))
                    es.ApplySuperconductDebuff();
            }
            reactionName = "Superconduct";
            ClearElement();
        }
        // Electrocharged
        else if ((currentElement == ElementType.Electro && triggerElement == ElementType.Hydro) ||
                 (currentElement == ElementType.Hydro && triggerElement == ElementType.Electro))
        {
            StartCoroutine(ElectrochargedRoutine(rawDamage, 3, new HashSet<EnemyElementalSystem> { this }));
            reactionName = "Electrocharged";
            ClearElement();
        }
        // Burning
        else if ((currentElement == ElementType.Dendro && triggerElement == ElementType.Pyro) ||
                 (currentElement == ElementType.Pyro && triggerElement == ElementType.Dendro))
        {
            StartCoroutine(BurningRoutine(rawDamage));
            reactionName = "Burning";
            ClearElement();
        }
        // Bloom
        else if ((currentElement == ElementType.Dendro && triggerElement == ElementType.Hydro) ||
                 (currentElement == ElementType.Hydro && triggerElement == ElementType.Dendro))
        {
            int spawnCount = Random.Range(1, 4);
            for (int i = 0; i < spawnCount; i++)
            {
                if (bloomPrefabs.Length > 0)
                {
                    Instantiate(bloomPrefabs[Random.Range(0, bloomPrefabs.Length)], transform.position + (Vector3)Random.insideUnitCircle, Quaternion.identity);
                }
            }
            reactionName = "Bloom";
            ClearElement();
        }
        else
        {
            reacted = false;
        }

        if (reacted)
        {
            ShowReactionTriggerElement(triggerElement);
            ShowReactionTextPopup(reactionName);
        }

        return reacted;
    }

    private void ApplyFinalDamage(float finalDamage, ElementType type, bool isReaction, bool isCrit, Vector2 knockback, Vector3 pos)
    {
        if (superconductTimer > 0 && enemyController.HasShield())
        {
            finalDamage *= 2f; 
        }

        enemyController.ProcessFinalDamage(finalDamage, type, isReaction, isCrit, knockback, pos);
    }

    public void ForceApplyElement(ElementType element)
    {
        currentElement = element;
        elementTimer = MAX_ELEMENT_TIME;
        SpawnElementIconPopup(element);
        float dummyMultiplier = 1f;
        ApplyBaseElementEffect(element, ref dummyMultiplier);
        UpdateUI();
    }

    public void ApplySuperconductDebuff()
    {
        superconductTimer = 8f;
    }

    private void AddLogosStock()
    {
        if (logosStocks < MAX_LOGOS_STOCKS)
        {
            logosStocks++;
            enemyController.AdjustMaxLogos(-5f);
            if (logosStocks == MAX_LOGOS_STOCKS)
            {
                enemyController.MultiplyLogosDepletionDelay(3f);
            }
        }
        ShowReactionTextPopup("Logos Imprint");
        UpdateUI();
    }

    public void ConsumeLogosStock()
    {
        if (logosStocks > 0)
        {
            if (logosStocks == MAX_LOGOS_STOCKS)
            {
                enemyController.MultiplyLogosDepletionDelay(1f / 3f); // Revert
            }
            logosStocks--;
            enemyController.AdjustMaxLogos(5f);
        }
        UpdateUI();
    }

    private void ClearElement()
    {
        currentElement = ElementType.None;
        elementTimer = 0f;
        hasTakenGeoHit = false;
        
        enemyController.SetSpeedMultiplier(1f);
        enemyController.SetKnockbackResistanceModifier(0f);
        
        UpdateUI();
    }

    private bool IsSwirlable(ElementType e)
    {
        return e == ElementType.Pyro || e == ElementType.Hydro || e == ElementType.Cryo || e == ElementType.Electro;
    }

    private void SpawnElementIconPopup(ElementType type)
    {
        if (type == ElementType.None || type == ElementType.Logos) return;
        if (elementIconPopupPrefab == null) return;

        GameObject popupObj = Instantiate(elementIconPopupPrefab, transform.position + Vector3.up * 2f, Quaternion.identity);
        
        if (popupObj.TryGetComponent(out ElementIconPopup popup))
        {
            popup.Setup(GetSpriteForElement(type));
        }
    }

    private void ShowReactionTextPopup(string reactionName)
    {
        if (string.IsNullOrEmpty(reactionName)) return;

        bool isLogosImprint = reactionName == "Logos Imprint";
        bool isSameReaction = reactionName == lastDisplayedReaction;
        bool isPastDelay = Time.time - lastReactionDisplayTime >= 3f;

        // Display if it's Logos Imprint, or if it's a new reaction, or if enough time has passed since the last display
        if (isLogosImprint || !isSameReaction || isPastDelay)
        {
            lastDisplayedReaction = reactionName;
            lastReactionDisplayTime = Time.time;

            if (damagePopupPrefab != null)
            {
                // Instantiate at the enemy position (slightly offset upwards visually if needed, but the prefab itself floats)
                GameObject popup = Instantiate(damagePopupPrefab, transform.position, Quaternion.identity);
                if (popup.TryGetComponent(out DamagePopup damagePopup))
                {
                    damagePopup.SetupReaction(reactionName);
                }
            }
        }
    }

    // --- UI Logic ---

    private void UpdateUI()
    {
        // Update Element 1
        if (element1Icon != null)
        {
            if (currentElement != ElementType.None)
            {
                element1Icon.sprite = GetSpriteForElement(currentElement);
                element1Icon.enabled = true;
            }
            else
            {
                element1Icon.enabled = false;
            }
        }

        // Update Logos Stocks
        for (int i = 0; i < logosStockIcons.Length; i++)
        {
            if (logosStockIcons[i] != null)
            {
                if (i < logosStocks)
                {
                    logosStockIcons[i].sprite = logosSprite;
                    logosStockIcons[i].enabled = true;
                }
                else
                {
                    logosStockIcons[i].enabled = false;
                }
            }
        }
    }

    private void ShowReactionTriggerElement(ElementType triggerElement)
    {
        if (element2Icon != null && triggerElement != ElementType.None)
        {
            element2Icon.sprite = GetSpriteForElement(triggerElement);
            element2Icon.enabled = true;
            element2DisplayTimer = 0.4f; // Keep it displayed for exactly 0.4 seconds
        }
    }

    private Sprite GetSpriteForElement(ElementType type)
    {
        switch (type)
        {
            case ElementType.Anemo: return anemoSprite;
            case ElementType.Cryo: return cryoSprite;
            case ElementType.Dendro: return dendroSprite;
            case ElementType.Electro: return electroSprite;
            case ElementType.Geo: return geoSprite;
            case ElementType.Hydro: return hydroSprite;
            case ElementType.Pyro: return pyroSprite;
            case ElementType.Logos: return logosSprite;
            default: return null;
        }
    }

    // --- Coroutines for DoT / Delayed effects ---

    private IEnumerator ElectrochargedRoutine(float rawDamage, int jumpsRemaining, HashSet<EnemyElementalSystem> visited)
    {
        // Deal damage twice with 0.1s gap
        enemyController.ProcessFinalDamage(rawDamage, ElementType.Electro, true, false, Vector2.zero, transform.position);

        if (jumpsRemaining > 0)
        {
            Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(transform.position, aoeRadius);
            int jumpsUsed = 0;

            foreach (var col in hitEnemies)
            {
                if (jumpsUsed >= jumpsRemaining) break;
                if (!col.CompareTag("Enemy")) continue;
                if (!col.TryGetComponent(out EnemyElementalSystem es)) continue;
                if (es == this || visited.Contains(es)) continue;
                if (es.currentElement != ElementType.Hydro) continue;

                visited.Add(es);
                es.ClearElement();
                es.StartCoroutine(es.ElectrochargedRoutine(rawDamage, 0, visited));
                jumpsUsed++;
            }
        }

        yield return new WaitForSeconds(0.1f);
        enemyController.ProcessFinalDamage(rawDamage, ElementType.Electro, true, false, Vector2.zero, transform.position);
    }

    private IEnumerator BurningRoutine(float rawDamage)
    {
        float totalDamage = rawDamage * 17f;
        float ticks = 8f / 0.2f;
        float damagePerTick = totalDamage / ticks;

        for (int i = 0; i < ticks; i++)
        {
            if (enemyController == null || enemyController.currentState == EnemyController.EnemyState.Dead) break;
            
            // Burning triggers crit chance calculation natively inside ProcessFinalDamage
            enemyController.ProcessFinalDamage(damagePerTick, ElementType.Pyro, true, false, Vector2.zero, transform.position);
            yield return new WaitForSeconds(0.2f);
        }
    }
}