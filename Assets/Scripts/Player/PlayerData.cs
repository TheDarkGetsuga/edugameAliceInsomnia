using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class PlayerData
{
    [Header("Player Info")]
    public string playerName = "Player";

    [Header("Campfire Checkpoint")]
    public string lastSavedScene = "";
    public string lastCampfireId = "";
    public float playtimeSeconds = 0f;

    [Header("Towers Specific")]
    public string towerSubject = "";

    [Header("Movement Data")]
    public float moveSpeed = 6.0f;
    public int maxAirJumps = 1;
    public int maxAirDashes = 1;
    public float dashPower = 40f;
    public float dashCooldown = 0.4f;
    public float wallJumpForceY = 32f;
    public float maxStamina = 100f;

    [Header("Currency Data")]
    public int souls = 0;

    [Header("Health & Shield Data")]
    public int maxHealth = 100;
    public int currentHealth = 100;
    public int maxShield = 50;
    public int currentShield = 50;

    [Header("Abyssal Corruption")]
    public int abyssalCorruption = 0;

    [Header("Inventory - Simple Dictionary")]
    public SimpleInventory inventory = new SimpleInventory();

    // ----------------- Constructors -----------------

    public PlayerData()
    {
        playerName = "Player";
        lastSavedScene = "";
        lastCampfireId = "";
        towerSubject = "";
        playtimeSeconds = 0f;
        moveSpeed = 6.0f;
        maxAirJumps = 1;
        maxAirDashes = 1;
        dashPower = 40f;
        dashCooldown = 0.4f;
        wallJumpForceY = 32f;
        maxStamina = 100f;
        souls = 0;
        maxHealth = 100;
        currentHealth = 100;
        maxShield = 50;
        currentShield = 50;
        abyssalCorruption = 0;
        inventory = new SimpleInventory();
    }

    public PlayerData(PlayerMovement2D player)
    {
        playerName = "Player";
        lastSavedScene = "";
        lastCampfireId = "";
        towerSubject = "";
        playtimeSeconds = 0f;
        moveSpeed = player.moveSpeed;
        maxAirJumps = player.maxAirJumps;
        maxAirDashes = player.maxAirDashes;
        dashPower = player.dashPower;
        dashCooldown = player.dashCooldown;
        wallJumpForceY = player.wallJumpForceY;
        maxStamina = player.maxStamina;
        souls = 0;
        maxHealth = 100;
        currentHealth = maxHealth;
        maxShield = 50;
        currentShield = maxShield;
        abyssalCorruption = 0;
        inventory = new SimpleInventory();
    }

    public PlayerData(PlayerMovement2D player, int currentSouls, int currentHp, int maxHp, int currentSh, int maxSh, int abyssalCorr = 0)
    {
        playerName = "Player";
        lastSavedScene = "";
        lastCampfireId = "";
        towerSubject = "";
        playtimeSeconds = 0f;
        moveSpeed = player.moveSpeed;
        maxAirJumps = player.maxAirJumps;
        maxAirDashes = player.maxAirDashes;
        dashPower = player.dashPower;
        dashCooldown = player.dashCooldown;
        wallJumpForceY = player.wallJumpForceY;
        maxStamina = player.maxStamina;
        souls = currentSouls;
        currentHealth = currentHp;
        maxHealth = maxHp;
        currentShield = currentSh;
        maxShield = maxSh;
        abyssalCorruption = abyssalCorr;
        inventory = new SimpleInventory();
    }

    // ----------------- Methods -----------------

    public void ApplyToPlayer(PlayerMovement2D player, PlayerHealth healthComponent)
    {
        player.moveSpeed = moveSpeed;
        player.maxAirJumps = maxAirJumps;
        player.maxAirDashes = maxAirDashes;
        player.dashPower = dashPower;
        player.dashCooldown = dashCooldown;
        player.wallJumpForceY = wallJumpForceY;
        player.maxStamina = maxStamina;

        if (healthComponent != null)
        {
            healthComponent.SetMaxHealth(maxHealth);
            healthComponent.SetCurrentHealth(currentHealth);
            healthComponent.SetMaxShield(maxShield);
            healthComponent.SetCurrentShield(currentShield);
            healthComponent.SetAbyssalCorruption(abyssalCorruption);
        }
    }

    public string GetFormattedPlaytime()
    {
        TimeSpan time = TimeSpan.FromSeconds(playtimeSeconds);
        return string.Format("{0:D2}:{1:D2}:{2:D2}", (int)time.TotalHours, time.Minutes, time.Seconds);
    }
}

[System.Serializable]
public class SimpleInventory
{
    public List<string> itemIds = new List<string>();
    public List<int> quantities = new List<int>();
    public List<string> unlockedSkillIDs = new List<string>();

    public int this[string itemId]
    {
        get => GetQuantity(itemId);
        set => SetQuantity(itemId, value);
    }

    public int GetQuantity(string itemId)
    {
        int index = itemIds.IndexOf(itemId);
        return index >= 0 ? quantities[index] : 0;
    }

    public void SetQuantity(string itemId, int quantity)
    {
        if (string.IsNullOrEmpty(itemId)) return;
        int index = itemIds.IndexOf(itemId);
        if (quantity <= 0)
        {
            if (index >= 0) { itemIds.RemoveAt(index); quantities.RemoveAt(index); }
        }
        else
        {
            if (index >= 0) quantities[index] = quantity;
            else { itemIds.Add(itemId); quantities.Add(quantity); }
        }
    }

    public void AddQuantity(string itemId, int amount)
    {
        if (amount <= 0) return;
        SetQuantity(itemId, GetQuantity(itemId) + amount);
    }

    public bool RemoveQuantity(string itemId, int amount)
    {
        if (amount <= 0) return false;
        int current = GetQuantity(itemId);
        if (current >= amount) { SetQuantity(itemId, current - amount); return true; }
        return false;
    }

    public bool HasItem(string itemId, int amount = 1) => GetQuantity(itemId) >= amount;
    public bool ContainsKey(string itemId) => itemIds.Contains(itemId);
    public int Count => itemIds.Count;

    public Dictionary<string, int> ToDictionary()
    {
        var dict = new Dictionary<string, int>();
        for (int i = 0; i < itemIds.Count; i++) dict[itemIds[i]] = quantities[i];
        return dict;
    }

    public List<KeyValuePair<string, int>> GetAllItems()
    {
        var items = new List<KeyValuePair<string, int>>();
        for (int i = 0; i < itemIds.Count; i++) items.Add(new KeyValuePair<string, int>(itemIds[i], quantities[i]));
        return items;
    }

    public void Clear() { itemIds.Clear(); quantities.Clear(); }
}