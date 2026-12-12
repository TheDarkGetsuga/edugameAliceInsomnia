using UnityEngine;
using System.IO;

public static class SaveLoadSystem
{
    public enum GameMode { Story, Towers, Endless }

    private static readonly string SAVE_FOLDER = Application.persistentDataPath + "/SaveData/";
    public const string DEFAULT_PLAYER_NAME = "Alice";

    public static System.Action OnDataSaved;
    public static System.Action OnDataLoaded;

    static SaveLoadSystem()
    {
        if (!Directory.Exists(SAVE_FOLDER))
        {
            Directory.CreateDirectory(SAVE_FOLDER);
        }
    }

    private static string GetSaveFilePath(GameMode mode, int slot = 1)
    {
        switch (mode)
        {
            case GameMode.Towers:
                return SAVE_FOLDER + "Tower_Save.json";
            case GameMode.Endless:
                return SAVE_FOLDER + "Endless_Save.json";
            case GameMode.Story:
            default:
                return SAVE_FOLDER + $"Story_Slot_{slot}_Save.json";
        }
    }

    private static string GetInventoryFilePath(GameMode mode, int slot = 1)
    {
        switch (mode)
        {
            case GameMode.Towers:
                return SAVE_FOLDER + "Tower_Inv.json";
            case GameMode.Endless:
                return SAVE_FOLDER + "Endless_Inv.json";
            case GameMode.Story:
            default:
                return SAVE_FOLDER + $"Story_Slot_{slot}_Inv.json";
        }
    }

    // ---------------- PLAYER DATA ----------------
    public static void SavePlayerData(PlayerData data, GameMode mode, int slot = 1)
    {
        try
        {
            string json = JsonUtility.ToJson(data, true);
            string filePath = GetSaveFilePath(mode, slot);

            File.WriteAllText(filePath, json);
            Debug.Log($"Player data saved to {filePath}");
            OnDataSaved?.Invoke();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to save player data: {e.Message}");
        }
    }

    public static PlayerData LoadPlayerData(GameMode mode, int slot = 1)
    {
        string filePath = GetSaveFilePath(mode, slot);

        if (!File.Exists(filePath))
        {
            Debug.Log($"No save file found for {mode} (Slot {slot}), creating new player data with defaults");
            return new PlayerData { playerName = DEFAULT_PLAYER_NAME };
        }

        try
        {
            string json = File.ReadAllText(filePath);
            PlayerData data = JsonUtility.FromJson<PlayerData>(json);
            OnDataLoaded?.Invoke();
            return data;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to load player data: {e.Message}");
            return new PlayerData { playerName = DEFAULT_PLAYER_NAME };
        }
    }

    // ---------------- INVENTORY DATA ----------------
    public static void SaveInventory(SimpleInventory inventory, GameMode mode, int slot = 1)
    {
        try
        {
            string json = JsonUtility.ToJson(inventory, true);
            string filePath = GetInventoryFilePath(mode, slot);

            File.WriteAllText(filePath, json);
            Debug.Log($"Inventory saved to {filePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to save inventory: {e.Message}");
        }
    }

    public static SimpleInventory LoadInventory(GameMode mode, int slot = 1)
    {
        string filePath = GetInventoryFilePath(mode, slot);

        if (!File.Exists(filePath))
        {
            Debug.Log($"No inventory file found for {mode} (Slot {slot}), creating new inventory.");
            return new SimpleInventory();
        }

        try
        {
            string json = File.ReadAllText(filePath);
            SimpleInventory inventory = JsonUtility.FromJson<SimpleInventory>(json);
            return inventory ?? new SimpleInventory();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to load inventory: {e.Message}");
            return new SimpleInventory();
        }
    }

    // ---------------- UTILS ----------------
    public static bool SaveFileExists(GameMode mode, int slot = 1)
    {
        return File.Exists(GetSaveFilePath(mode, slot));
    }

    public static void DeleteSaveFile(GameMode mode, int slot = 1)
    {
        string filePath = GetSaveFilePath(mode, slot);
        if (File.Exists(filePath)) File.Delete(filePath);

        string invPath = GetInventoryFilePath(mode, slot);
        if (File.Exists(invPath)) File.Delete(invPath);
    }

    public static string GetSavePath(GameMode mode, int slot = 1)
    {
        return GetSaveFilePath(mode, slot);
    }
}