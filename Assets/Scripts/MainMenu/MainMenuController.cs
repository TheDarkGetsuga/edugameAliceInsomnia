using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [System.Serializable]
    public struct SceneNameMapping
    {
        public string actualSceneName;
        public string displaySceneName;
    }

    [System.Serializable]
    public struct SubjectSlotSetup
    {
        public Button subjectButton;
        public string subjectName;
    }

    [Header("Audio & Transitions")]
    public AudioSource bgmSource;
    public AudioClip menuBGM;
    public Image fadeOverlay;
    public float transitionDuration = 1.0f;

    [Header("UI Panels")]
    public GameObject mainPanel;
    public GameObject loadGamePanel;
    public GameObject towerSelectPanel;
    public GameObject selectSubjectPanel;
    
    [Header("Confirmation & Prompts")]
    public GameObject confirmDeletePanel;
    public GameObject namePromptPanel;
    public TMP_InputField nameInputField;

    [Header("Save Slots & Subjects")]
    public Button[] saveSlotButtons = new Button[10];
    public List<SceneNameMapping> sceneNames = new List<SceneNameMapping>();
    public string startingSceneName = "Level1";
    public SubjectSlotSetup[] subjectSlots;

    private bool isCreatingNewGame = false;
    private int selectedSlotIndex = -1;
    private string selectedTowerDifficulty = "";

    private void Start()
    {
        // Setup BGM
        if (bgmSource != null && menuBGM != null)
        {
            bgmSource.clip = menuBGM;
            bgmSource.loop = true;
            bgmSource.Play();
        }

        // Setup Fade Overlay
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.color = new Color(0f, 0f, 0f, 0f);
            fadeOverlay.raycastTarget = false; // Allow clicking through it
        }

        // Bind Subject Buttons dynamically
        foreach (var slot in subjectSlots)
        {
            if (slot.subjectButton != null)
            {
                string sName = slot.subjectName; // Capture variable for closure
                slot.subjectButton.onClick.RemoveAllListeners();
                slot.subjectButton.onClick.AddListener(() => OnClick_TowerSubject(sName));
            }
        }

        ShowPanel(mainPanel);
    }

    // ---------- MAIN MENU BUTTONS ----------

    public void OnClick_NewGame()
    {
        isCreatingNewGame = true;
        PopulateSaveSlots();
        ShowPanel(loadGamePanel);
    }

    public void OnClick_LoadGame()
    {
        isCreatingNewGame = false;
        PopulateSaveSlots();
        ShowPanel(loadGamePanel);
    }

    public void OnClick_Towers()
    {
        ShowPanel(towerSelectPanel);
    }

    public void OnClick_Infinite()
    {
        PlayerData infiniteData = new PlayerData();
        infiniteData.playerName = "Alice";
        infiniteData.lastSavedScene = "Onslaught";
        
        SaveLoadSystem.SavePlayerData(infiniteData, SaveLoadSystem.GameMode.Endless, 1);
        
        PlayerPrefs.SetInt("CurrentSaveSlot", 1);
        PlayerPrefs.SetInt("CurrentGameMode", (int)SaveLoadSystem.GameMode.Endless);
        PlayerPrefs.Save();

        GameManager.isInitialMenuLoad = true;
        StartCoroutine(TransitionToSceneCoroutine("Onslaught"));
    }

    public void OnClick_BackToMain()
    {
        ShowPanel(mainPanel);
    }

    public void OnClick_BackToTowers()
    {
        ShowPanel(towerSelectPanel);
    }

    // ---------- SAVE SLOT LOGIC ----------

    private void PopulateSaveSlots()
    {
        for (int i = 0; i < saveSlotButtons.Length; i++)
        {
            int slotNumber = i + 1;
            TMP_Text buttonText = saveSlotButtons[i].GetComponentInChildren<TMP_Text>();
            
            bool exists = SaveLoadSystem.SaveFileExists(SaveLoadSystem.GameMode.Story, slotNumber);
            
            if (exists)
            {
                PlayerData data = SaveLoadSystem.LoadPlayerData(SaveLoadSystem.GameMode.Story, slotNumber);
                string dName = GetDisplayName(data.lastSavedScene);
                buttonText.text = $"{data.playerName}: {dName} - {data.GetFormattedPlaytime()}";
            }
            else
            {
                buttonText.text = "Empty Slot";
            }

            saveSlotButtons[i].onClick.RemoveAllListeners();
            int capturedIndex = slotNumber;
            saveSlotButtons[i].onClick.AddListener(() => OnSlotSelected(capturedIndex));
        }
    }

    private void OnSlotSelected(int slotNumber)
    {
        selectedSlotIndex = slotNumber;
        bool exists = SaveLoadSystem.SaveFileExists(SaveLoadSystem.GameMode.Story, selectedSlotIndex);

        if (isCreatingNewGame)
        {
            if (exists)
            {
                loadGamePanel.SetActive(false);
                confirmDeletePanel.SetActive(true);
            }
            else
            {
                PromptForPlayerName();
            }
        }
        else
        {
            if (exists)
            {
                LoadSelectedSlot();
            }
        }
    }

    // ---------- CONFIRMATION & NAME PROMPT ----------

    public void OnClick_ConfirmDeleteYes()
    {
        confirmDeletePanel.SetActive(false);
        SaveLoadSystem.DeleteSaveFile(SaveLoadSystem.GameMode.Story, selectedSlotIndex);
        PromptForPlayerName();
    }

    public void OnClick_ConfirmDeleteNo()
    {
        confirmDeletePanel.SetActive(false);
        loadGamePanel.SetActive(true);
    }

    private void PromptForPlayerName()
    {
        loadGamePanel.SetActive(false);
        nameInputField.text = "Alice";
        namePromptPanel.SetActive(true);
    }

    public void OnClick_ConfirmName()
    {
        string pName = string.IsNullOrWhiteSpace(nameInputField.text) ? "Alice" : nameInputField.text;
        namePromptPanel.SetActive(false);

        PlayerData newSave = new PlayerData();
        newSave.playerName = pName;
        newSave.lastSavedScene = startingSceneName;
        
        SaveLoadSystem.SavePlayerData(newSave, SaveLoadSystem.GameMode.Story, selectedSlotIndex);

        LoadSelectedSlot();
    }

    public void OnClick_CancelNamePrompt()
    {
        namePromptPanel.SetActive(false);
        loadGamePanel.SetActive(true);
        PopulateSaveSlots();
    }

    // ---------- TOWERS LOGIC ----------

    public void OnClick_TowerDifficulty(string difficulty)
    {
        selectedTowerDifficulty = difficulty;
        towerSelectPanel.SetActive(false);
        selectSubjectPanel.SetActive(true);
    }

    public void OnClick_TowerSubject(string subjectName)
    {
        string sceneToLoad = "Towers_" + selectedTowerDifficulty;

        PlayerData towerData = new PlayerData();
        towerData.playerName = "Alice";
        towerData.lastSavedScene = sceneToLoad;
        towerData.towerSubject = subjectName; // Save specific subject
        
        // Save to slot 1 of Towers mode (acts as the single rogue-like save)
        SaveLoadSystem.SavePlayerData(towerData, SaveLoadSystem.GameMode.Towers, 1);

        PlayerPrefs.SetInt("CurrentSaveSlot", 1);
        PlayerPrefs.SetInt("CurrentGameMode", (int)SaveLoadSystem.GameMode.Towers);
        PlayerPrefs.Save();

        GameManager.isInitialMenuLoad = true;
        StartCoroutine(TransitionToSceneCoroutine(sceneToLoad));
    }

    // ---------- EXECUTION & TRANSITION LOGIC ----------

    private void LoadSelectedSlot()
    {
        PlayerData data = SaveLoadSystem.LoadPlayerData(SaveLoadSystem.GameMode.Story, selectedSlotIndex);
        
        PlayerPrefs.SetInt("CurrentSaveSlot", selectedSlotIndex);
        PlayerPrefs.SetInt("CurrentGameMode", (int)SaveLoadSystem.GameMode.Story);
        PlayerPrefs.Save();

        GameManager.isInitialMenuLoad = true;
        
        string sceneToLoad = string.IsNullOrEmpty(data.lastSavedScene) ? startingSceneName : data.lastSavedScene;
        StartCoroutine(TransitionToSceneCoroutine(sceneToLoad));
    }

    private IEnumerator TransitionToSceneCoroutine(string sceneName)
    {
        // Block UI clicking during fade
        if (fadeOverlay != null) fadeOverlay.raycastTarget = true; 

        float timer = 0f;
        float startVolume = bgmSource != null ? bgmSource.volume : 0f;

        while (timer < transitionDuration)
        {
            timer += Time.deltaTime;
            float t = timer / transitionDuration;

            if (fadeOverlay != null)
            {
                Color c = fadeOverlay.color;
                c.a = t;
                fadeOverlay.color = c;
            }

            if (bgmSource != null)
            {
                bgmSource.volume = Mathf.Lerp(startVolume, 0f, t);
            }

            yield return null;
        }

        SceneManager.LoadScene(sceneName);
    }

    // ---------- HELPERS ----------

    private void ShowPanel(GameObject panelToShow)
    {
        mainPanel.SetActive(false);
        loadGamePanel.SetActive(false);
        towerSelectPanel.SetActive(false);
        selectSubjectPanel.SetActive(false);
        confirmDeletePanel.SetActive(false);
        namePromptPanel.SetActive(false);

        panelToShow.SetActive(true);
    }

    private string GetDisplayName(string actualName)
    {
        if (string.IsNullOrEmpty(actualName)) return "Starting Area";

        foreach (var mapping in sceneNames)
        {
            if (mapping.actualSceneName == actualName)
                return mapping.displaySceneName;
        }
        return actualName;
    }
}