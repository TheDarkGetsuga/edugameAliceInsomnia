using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class TurnBasedCombatManager : MonoBehaviour
{
    // TODO: Systems for enemy turn reactions dont feel good at all, gotta rework it for better handling
    // Should lay groundwork for status effects, enemy skills, SFX+VFX and animation callers
    public static TurnBasedCombatManager Instance;
    public enum BattleState { PlayerTurn, EnemyReaction, Busy, Won, Lost, Escaped }
    public enum PendingAction { Attack, Skill, Item, Defend, Escape, Reaction }
    public BattleState state;
    private PendingAction currentAction;
    [Header("Setup")]
    public Subject levelSubject; 
    public CombatUnit playerUnit;
    public CombatUnit enemyUnit;
    public CombatUIManager ui;
    public ChapterLibrary[] allChapters;
    [Header("Databases")]
    public List<SkillSO> skillDatabase;
    [Header("Balance Settings")]
    [SerializeField] private float baseReactionTime = 5.0f;
    private int staggerCount = 0;
    private SkillSO selectedSkill;
    private string selectedItemID;
    private bool isPreemptiveDefending = false;
    private void Awake() => Instance = this;
    public void InitializeBattle(CombatUnit p, CombatUnit e)
    {
        playerUnit = p;
        enemyUnit = e;
        GameManager gm = FindFirstObjectByType<GameManager>();
        playerUnit.Setup(gm.GetSouls(), gm.playerHealth);   
        enemyUnit.currentHP = enemyUnit.maxHP;
        enemyUnit.currentShield = enemyUnit.maxShield;
        ui.SetSubjectText(levelSubject.ToString());
        StartPlayerTurn();
    }

    private void StartPlayerTurn()
    {
        state = BattleState.PlayerTurn;
        isPreemptiveDefending = false; // Reset defense for the new turn
        ui.OpenPanel(ui.actionMenu);
        ui.combatOptions.SetActive(true);
        ui.reactionOptions.SetActive(false);
        ui.UpdateStatus(playerUnit, true);
    }
    public void OnAttackSelected() 
    { 
        currentAction = PendingAction.Attack; 
        ui.OpenPanel(ui.difficultyMenu);
    }

    public void OnSkillMenuSelected()
    {
        if (playerUnit.currentMana <= 0)
        {
            Debug.Log("Not enough mana to use skills!");
            return;
        }
        // we should filter list using GameManager save data later
        ui.PopulateSkillList(skillDatabase, (id) => {
            selectedSkill = skillDatabase.Find(s => s.skillID == id);
            currentAction = PendingAction.Skill;
            ui.OpenPanel(ui.difficultyMenu);
        });
        ui.OpenPanel(ui.skillSelector);
    }
    public void OnItemMenuSelected()
    {
        var inv = InventoryManager.Instance.GetInventory();
        ui.PopulateItemList(inv, InventoryManager.Instance.allItems, (id) => {
            selectedItemID = id;
            currentAction = PendingAction.Item;
            ui.OpenPanel(ui.difficultyMenu);
        });
        ui.OpenPanel(ui.itemSelector);
    }
    public void OnDefendSelected()
    {
        currentAction = PendingAction.Defend;
        ui.OpenPanel(ui.difficultyMenu);
    }
    public void OnEscapeSelected()
    {
        currentAction = PendingAction.Escape;
        ui.OpenPanel(ui.difficultyMenu);
    }
    public void OnReactionSelected(int reactionType) 
    {
        currentAction = PendingAction.Reaction;
        Time.timeScale = 0f; 
        ui.OpenPanel(ui.difficultyMenu);
    }
    public void OnBackButton()
    {
        if (state == BattleState.PlayerTurn) 
        {
            ui.OpenPanel(ui.actionMenu);
        } 
        else if (state == BattleState.EnemyReaction) 
        {
            Time.timeScale = 0.2f; 
            ui.OpenPanel(ui.actionMenu);
            ui.combatOptions.SetActive(false);
            ui.reactionOptions.SetActive(true);
        }
    }
    public void OnDifficultySelected(int diffIndex)
    {
        Difficulty diff = (Difficulty)diffIndex;
        Question q = GetQuestionForEnemy(diff);
        Time.timeScale = 0f;

        ui.ShowQuestion(q, 0, (correct) => {
            Time.timeScale = 1.0f; 
            
            // Centralized resolution hub
            switch (currentAction)
            {
                case PendingAction.Attack: HandleAttackResult(correct, diff); break;
                case PendingAction.Skill: HandleSkillResult(correct, diff); break;
                case PendingAction.Item: HandleItemResult(correct, diff); break;
                case PendingAction.Defend: HandleDefendResult(correct, diff); break;
                case PendingAction.Escape: HandleEscapeResult(correct, diff); break;
                case PendingAction.Reaction: HandleReactionResult(correct, diff); break;
            }
        });
    }
    // --- RESOLUTION LOGIC ---
    private void HandleAttackResult(bool correct, Difficulty diff)
    {
        if (correct && Random.Range(0, 100) > GetMissChance(diff, enemyUnit.unitStrength))
        {
            bool isCrit = (enemyUnit.unitStrength == Difficulty.Easy && diff == Difficulty.Hard);
            enemyUnit.TakeDamage(CalculateDamage(diff, isCrit));
        }
        playerUnit.currentMana = Mathf.Min(playerUnit.maxMana, playerUnit.currentMana + 1);
        StartCoroutine(EnemyTurnTrigger());
    }

    private void HandleSkillResult(bool correct, Difficulty diff)
    {
        if (correct)
        {
            playerUnit.currentMana = Mathf.Max(0, playerUnit.currentMana - selectedSkill.manaCost);
            enemyUnit.TakeDamage(CalculateDamage(diff, false) * selectedSkill.damageMultiplier);
            if (selectedSkill.hitEffectPrefab) Instantiate(selectedSkill.hitEffectPrefab, enemyUnit.transform.position, Quaternion.identity);
        }
        StartCoroutine(EnemyTurnTrigger());
    }
    private void HandleItemResult(bool correct, Difficulty diff)
    {
        if (correct)
        {
            // For now, items heal a flat 25% health. You can expand this logic later.
            InventoryManager.Instance.RemoveItem(selectedItemID, 1);
            playerUnit.currentHP = Mathf.Min(playerUnit.maxHP, playerUnit.currentHP + (playerUnit.maxHP * 0.25f));
            Debug.Log($"Used item {selectedItemID}.");
        }
        StartCoroutine(EnemyTurnTrigger());
    }
    private void HandleDefendResult(bool correct, Difficulty diff)
    {
        if (correct)
        {
            // Defensive actions have 50% lower failure rate than attacks
            float failChance = GetMissChance(diff, enemyUnit.unitStrength) * 0.5f;
            if (Random.Range(0, 100) > failChance)
            {
                isPreemptiveDefending = true;
                Debug.Log("Pre-emptive defense successful.");
            }
        }
        StartCoroutine(EnemyTurnTrigger());
    }
    private void HandleEscapeResult(bool correct, Difficulty diff)
    {
        if (correct)
        {
            float diffMod = diff == Difficulty.Easy ? 10f : (diff == Difficulty.Normal ? 25f : 50f);
            float escapeChance = 30f + (playerUnit.level - enemyUnit.level) * 5f + diffMod;
            
            if (Random.Range(0, 100) < escapeChance)
            {
                state = BattleState.Escaped;
                Debug.Log("Escaped successfully!");
                // Trigger Scene transition back to exploration here
                return;
            }
        }
        StartCoroutine(EnemyTurnTrigger());
    }
    private void HandleReactionResult(bool correct, Difficulty diff)
    {
        if (correct) 
        {
            staggerCount = 1; 
            Debug.Log("Enemy Staggered!");
        }
        StartPlayerTurn();
    }

    IEnumerator EnemyTurnTrigger()
    {
        ui.UpdateStatus(enemyUnit, false);
        if (enemyUnit.currentHP <= 0) { state = BattleState.Won; yield break; }
        state = BattleState.Busy;
        yield return new WaitForSeconds(1f);
        // --- PRE-EMPTIVE DEFENSE CHECK ---
        if (isPreemptiveDefending)
        {
            // Take 50% damage, skip reaction phase, and do NOT allow stagger
            playerUnit.TakeDamage(10f); // Reduced damage
            isPreemptiveDefending = false;
            StartPlayerTurn();
            yield break; 
        }
        // --- STAGGER CHECK ---
        if (staggerCount > 0)
        {
            staggerCount--;
            StartPlayerTurn();
            yield break;
        }
        // --- NORMAL ENEMY REACTION PHASE ---
        state = BattleState.EnemyReaction;
        ui.OpenPanel(ui.actionMenu);
        ui.combatOptions.SetActive(false);
        ui.reactionOptions.SetActive(true);

        float levelRatio = (float)playerUnit.level / (float)enemyUnit.level;
        float scaledTime = baseReactionTime * Mathf.Clamp(levelRatio, 0.4f, 1.2f);
        
        Time.timeScale = 0.2f; 
        float elapsed = 0;
        
        while (elapsed < scaledTime)
        {
            if (state != BattleState.EnemyReaction) yield break; 
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // FAILED REACTION (Time out)
        Time.timeScale = 1.0f;
        playerUnit.TakeDamage(20f); 
        StartPlayerTurn();
    }
    // --- HELPERS ---
    float CalculateDamage(Difficulty qDiff, bool isCrit)
    {
        float baseDamage = 10 + (playerUnit.level * 2.5f);
        float diffMult = qDiff == Difficulty.Easy ? 1.0f : (qDiff == Difficulty.Normal ? 1.5f : 2.2f);
        float levelFactor = Mathf.Clamp(1.0f + (playerUnit.level - enemyUnit.level) * 0.1f, 0.5f, 2.0f);
        return baseDamage * diffMult * levelFactor * (isCrit ? 2.0f : 1.0f);
    }

    float GetMissChance(Difficulty qDiff, Difficulty eStr)
    {
        if (eStr == Difficulty.Hard && qDiff == Difficulty.Easy) return 50f;
        if (eStr == Difficulty.Hard && qDiff == Difficulty.Hard) return 10f;
        return 20f;
    }

    Question GetQuestionForEnemy(Difficulty diff)
    {
        foreach (var lib in allChapters)
            if (lib.subject == levelSubject) return lib.GetRandomQuestion(diff);
        return null;
    }
}