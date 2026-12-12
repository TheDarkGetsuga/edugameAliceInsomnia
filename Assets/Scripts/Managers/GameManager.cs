using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static bool isInitialMenuLoad = false;

    [Header("Game Mode Settings")]
    public SaveLoadSystem.GameMode currentGameMode = SaveLoadSystem.GameMode.Story;
    [Range(1, 10)]
    public int currentSaveSlot = 1;

    [Header("References")]
    public PlayerMovement2D playerMovement;
    public PlayerHealth playerHealth;
    public InventoryManager inventoryManager;

    [Header("Currency")]
    [SerializeField] private int currentSouls = 0;

    [Header("Debug")]
    public bool showDebugLogs = true;

    private PlayerData currentPlayerData;
    private bool isGameplayScene = false;

    private void Awake()
    {
        currentSaveSlot = PlayerPrefs.GetInt("CurrentSaveSlot");
        currentGameMode = (SaveLoadSystem.GameMode)PlayerPrefs.GetInt("CurrentGameMode");
        // Check if we are in the main menu scene to stop tracking time/logic
        isGameplayScene = SceneManager.GetActiveScene().name != "_MainMenu";

        if (playerMovement == null && isGameplayScene)
            playerMovement = FindFirstObjectByType<PlayerMovement2D>();
        
        if (playerHealth == null && isGameplayScene)
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        
        if (inventoryManager == null && isGameplayScene)
            inventoryManager = FindFirstObjectByType<InventoryManager>();

        if (isGameplayScene)
        {
            if (playerMovement == null) Debug.LogError("GameManager: PlayerMovement2D not found!");
            if (playerHealth == null) Debug.LogError("GameManager: PlayerHealth not found!");
            if (inventoryManager == null) Debug.LogWarning("GameManager: InventoryManager not found!");
        }
        
        SaveLoadSystem.OnDataSaved += OnDataSaved;
        SaveLoadSystem.OnDataLoaded += OnDataLoaded;
    }

    private void Start()
    {
        if (isGameplayScene)
        {
            LoadGame();
        }
    }

    private void OnDestroy()
    {
        SaveLoadSystem.OnDataSaved -= OnDataSaved;
        SaveLoadSystem.OnDataLoaded -= OnDataLoaded;
    }

    private void Update()
    {
        // Track unscaled playtime (keeps ticking even if timescale is 0)
        if (isGameplayScene && currentPlayerData != null)
        {
            currentPlayerData.playtimeSeconds += Time.unscaledDeltaTime;
        }

        if (Application.isEditor && isGameplayScene)
        {
            if (Input.GetKeyDown(KeyCode.F5)) SaveGame("DebugScene", "DebugCampfire_01");
            else if (Input.GetKeyDown(KeyCode.F9)) LoadGame();
            else if (Input.GetKeyDown(KeyCode.F10)) ResetToDefaults();
        }
    }

    public void SaveGameAtCampfire(string sceneName, string campfireId)
    {
        SaveGame(sceneName, campfireId);
    }

    public void SaveGame(string sceneName = "", string campfireId = "")
    {
        if (playerMovement == null || playerHealth == null) return;

        // Carry over existing playtime and name
        float currentPlaytime = currentPlayerData != null ? currentPlayerData.playtimeSeconds : 0f;
        string pName = currentPlayerData != null ? currentPlayerData.playerName : "Player";

        currentPlayerData = new PlayerData(
            playerMovement,
            currentSouls,
            playerHealth.CurrentHealth,
            playerHealth.MaxHealth,
            playerHealth.CurrentShield,
            playerHealth.MaxShield);
            
        currentPlayerData.lastSavedScene = sceneName;
        currentPlayerData.lastCampfireId = campfireId;
        currentPlayerData.playtimeSeconds = currentPlaytime;
        currentPlayerData.playerName = pName;

        if (inventoryManager != null)
        {
            var runtimeDict = inventoryManager.GetInventory();
            SimpleInventory snap = new SimpleInventory();
            snap.Clear();
            if (runtimeDict != null)
            {
                foreach (var kv in runtimeDict)
                {
                    if (!string.IsNullOrEmpty(kv.Key) && kv.Value > 0)
                    {
                        snap.itemIds.Add(kv.Key);
                        snap.quantities.Add(kv.Value);
                    }
                }
            }

            currentPlayerData.inventory = snap;
            try { SaveLoadSystem.SaveInventory(currentPlayerData.inventory, currentGameMode, currentSaveSlot); }
            catch { }
        }

        SaveLoadSystem.SavePlayerData(currentPlayerData, currentGameMode, currentSaveSlot);

        if (showDebugLogs)
            Debug.Log($"Game saved! Scene: {sceneName}, Campfire: {campfireId}, Playtime: {currentPlayerData.GetFormattedPlaytime()}");
    }

    public void LoadGame()
    {
        if (playerMovement == null || playerHealth == null) return;

        currentPlayerData = SaveLoadSystem.LoadPlayerData(currentGameMode, currentSaveSlot);
        if (currentPlayerData == null) return;

        currentPlayerData.ApplyToPlayer(playerMovement, playerHealth);
        currentSouls = currentPlayerData.souls;

        if (isInitialMenuLoad && !string.IsNullOrEmpty(currentPlayerData.lastCampfireId))
        {
            PositionPlayerAtCampfire(currentPlayerData.lastCampfireId);
            isInitialMenuLoad = false;
        }

        SimpleInventory loadedInv = null;
        try { loadedInv = SaveLoadSystem.LoadInventory(currentGameMode, currentSaveSlot); }
        catch { loadedInv = currentPlayerData.inventory ?? new SimpleInventory(); }

        if (inventoryManager != null && loadedInv != null)
        {
            var existing = inventoryManager.GetInventory();
            if (existing != null)
            {
                var keys = new List<string>(existing.Keys);
                foreach (var k in keys)
                {
                    int qty = 0;
                    existing.TryGetValue(k, out qty);
                    if (qty > 0) inventoryManager.RemoveItem(k, qty);
                }
            }

            var loadedItems = loadedInv.GetAllItems();
            foreach (var kv in loadedItems)
            {
                if (!string.IsNullOrEmpty(kv.Key) && kv.Value > 0)
                    inventoryManager.AddItem(kv.Key, kv.Value);
            }
        }
    }

    private void PositionPlayerAtCampfire(string targetId)
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null) return;

        Campfire[] allCampfires = FindObjectsByType<Campfire>(FindObjectsSortMode.None);
        foreach (Campfire cf in allCampfires)
        {
            if (cf.campfireId == targetId)
            {
                Vector3 cfPos = cf.transform.position;
                playerObj.transform.position = new Vector3(cfPos.x, cfPos.y + 1f, playerObj.transform.position.z);
                return;
            }
        }
    }

    public void ResetToDefaults()
    {
        currentPlayerData = new PlayerData();
        currentPlayerData.ApplyToPlayer(playerMovement, playerHealth);
        currentSouls = 0;

        if (inventoryManager != null)
        {
            var existing = inventoryManager.GetInventory();
            if (existing != null)
            {
                var keys = new List<string>(existing.Keys);
                foreach (var k in keys)
                {
                    int qty = 0;
                    existing.TryGetValue(k, out qty);
                    if (qty > 0) inventoryManager.RemoveItem(k, qty);
                }
            }
        }

        SaveGame();
    }

    public void DeleteSave()
    {
        SaveLoadSystem.DeleteSaveFile(currentGameMode, currentSaveSlot);
        ResetToDefaults();
    }

    private void OnDataSaved() { }
    private void OnDataLoaded() { }

    public bool HasSaveFile() => SaveLoadSystem.SaveFileExists(currentGameMode, currentSaveSlot);
    public string GetSaveFilePath() => SaveLoadSystem.GetSavePath(currentGameMode, currentSaveSlot);

    public void AddSouls(int amount) => currentSouls += amount;
    public bool SpendSouls(int amount)
    {
        if (currentSouls >= amount) { currentSouls -= amount; return true; }
        return false;
    }
    public int GetSouls() => currentSouls;
    public void SetSouls(int amount) => currentSouls = Mathf.Max(0, amount);
    public void HealPlayer(int amount) { if (playerHealth != null) playerHealth.Heal(amount); }
    public void AddShieldToPlayer(int amount) { if (playerHealth != null) playerHealth.SetCurrentShield(Mathf.Min(playerHealth.CurrentShield + amount, playerHealth.MaxShield)); }
    public void AddStaminaToPlayer(float amount)
    {
        if (playerMovement != null)
            playerMovement.currentStamina = Mathf.Min(playerMovement.currentStamina + amount, playerMovement.maxStamina);
    }
}   