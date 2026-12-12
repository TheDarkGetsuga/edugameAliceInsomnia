using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class QuestionMinigameManager : MonoBehaviour
{
    public static QuestionMinigameManager Instance;

    [Header("UI References")]
    public GameObject questionPanel;
    public TextMeshProUGUI questionText;
    public GameObject promptPanel; 
    public GameObject[] buttonObjects;
    public TextMeshProUGUI[] buttonTexts;
    public GameObject continueButtonObj;
    public GameObject leaveButtonObj;

    [Header("Lightning Round UI")]
    public GameObject lightningPromptPanel;
    public GameObject lightningAcceptButtonObj;
    public GameObject lightningDeclineButtonObj;
    public GameObject lightningUIGroup;
    public Image lightningTimerBar;
    public TextMeshProUGUI lightningCounterText;

    [Header("Technical References")]
    public GraphicRaycaster uiRaycaster;
    public EventSystem eventSystem;

    [Header("Fade Transition")]
    public Image screenFader;
    public float fadeSpeed = 1.2f;
    public float timeSlowSpeed = 1.0f;

    [Header("Audio Settings")]
    public AudioSource uiAudioSource;
    public AudioClip correctSound;
    public AudioClip wrongSound;
    public AudioClip continueSound;
    public AudioClip leaveSound;
    public AudioClip perfectRoundSound;
    public AudioClip lightningCorrectSound;
    public AudioClip lightningWrongSound;

    [Header("Reward Prefabs")]
    public GameObject timeBonusPrefab;

    [Header("Player Reference")]
    public PlayerHealth playerHealth;

    [Header("Library Data")]
    public List<ChapterLibrary> chapterLibraries = new List<ChapterLibrary>(); 

    private bool isMinigameActive = false;
    private bool isTransitioning = false;
    private bool isLightningRound = false;
    private bool isResultsApplied = false; 
    private EnemyController currentEnemy;
    
    private int currentStreak = 0;
    private int maxStreakAllowed = 0;
    private Difficulty currentDifficulty;
    
    private int lightningCorrectCount = 0;
    private int lightningMaxQuestions = 0;
    private float lightningTimeRemaining = 0f;
    private float lightningMaxTime = 0f;

    private string correctAnswerString;
    private List<string> displayedOptions = new List<string>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        questionPanel.SetActive(false);
        promptPanel.SetActive(false);
        lightningPromptPanel.SetActive(false);
        lightningUIGroup.SetActive(false);
        if (screenFader != null) screenFader.color = new Color(0, 0, 0, 0);
    }

    private void Update()
    {
        if (!isMinigameActive || isTransitioning || isResultsApplied) return;

        if (Input.GetMouseButtonDown(0)) CheckForManualClick();

        if (isLightningRound)
        {
            lightningTimeRemaining -= Time.unscaledDeltaTime;
            lightningTimerBar.fillAmount = lightningTimeRemaining / lightningMaxTime;

            if (lightningTimeRemaining <= 0)
            {
                lightningTimeRemaining = 0;
                LeaveAndApplyRewards(); 
            }
        }
    }

    private void CheckForManualClick()
    {
        PointerEventData pointerData = new PointerEventData(eventSystem);
        pointerData.position = Input.mousePosition;
        List<RaycastResult> results = new List<RaycastResult>();
        uiRaycaster.Raycast(pointerData, results);

        foreach (RaycastResult result in results)
        {
            GameObject hit = result.gameObject;
            for (int i = 0; i < buttonObjects.Length; i++)
            {
                if (hit == buttonObjects[i] || hit.transform.IsChildOf(buttonObjects[i].transform))
                {
                    OnAnswerButtonPressed(i); return;
                }
            }
            if (hit == continueButtonObj || hit.transform.IsChildOf(continueButtonObj.transform)) { OnContinuePressed(); return; }
            if (hit == leaveButtonObj || hit.transform.IsChildOf(leaveButtonObj.transform)) { OnLeavePressed(); return; }
            if (hit == lightningAcceptButtonObj || hit.transform.IsChildOf(lightningAcceptButtonObj.transform)) { StartLightningRound(); return; }
            if (hit == lightningDeclineButtonObj || hit.transform.IsChildOf(lightningDeclineButtonObj.transform)) { LeaveAndApplyRewards(); return; }
        }
    }

    public void TryStartMinigame(EnemyController enemy)
    {
        if (isMinigameActive) return; 
        
        isMinigameActive = true;
        isLightningRound = false;
        isResultsApplied = false; 
        lightningCorrectCount = 0;
        currentEnemy = enemy;
        currentStreak = 0;
        currentDifficulty = enemy.enemyDifficulty;

        switch (currentDifficulty)
        {
            case Difficulty.Easy: maxStreakAllowed = 3; break;
            case Difficulty.Normal: maxStreakAllowed = 5; break;
            case Difficulty.Hard: maxStreakAllowed = 10; break;
        }

        StartCoroutine(EnterMinigameSequence());
    }

    private void OnAnswerButtonPressed(int index)
    {
        bool isCorrect = displayedOptions[index] == correctAnswerString;
        if (isLightningRound) HandleLightningAnswer(isCorrect);
        else HandleStandardAnswer(isCorrect);
    }

    private void HandleStandardAnswer(bool isCorrect)
    {
        if (isCorrect)
        {
            currentStreak++;
            PlaySound(correctSound);
            questionPanel.SetActive(false);
            if (currentStreak >= maxStreakAllowed)
            {
                PlaySound(perfectRoundSound);
                lightningPromptPanel.SetActive(true);
            }
            else promptPanel.SetActive(true);
        }
        else
        {
            PlaySound(wrongSound);
            if (currentStreak == 0) EndMinigameFailure();
            else LeaveAndApplyRewards();
        }
    }

    private void HandleLightningAnswer(bool isCorrect)
    {
        if (isCorrect) { lightningCorrectCount++; PlaySound(lightningCorrectSound); }
        else PlaySound(lightningWrongSound);

        lightningCounterText.text = $"{lightningCorrectCount} / {lightningMaxQuestions}";
        
        if (lightningCorrectCount >= lightningMaxQuestions) LeaveAndApplyRewards();
        else PrepareQuestionData();
    }

    private void StartLightningRound()
    {
        PlaySound(continueSound);
        isLightningRound = true;
        lightningPromptPanel.SetActive(false); 
        lightningUIGroup.SetActive(true);

        switch (currentDifficulty)
        {
            case Difficulty.Easy:   lightningMaxQuestions = 10; lightningMaxTime = 50f; break;
            case Difficulty.Normal: lightningMaxQuestions = 15; lightningMaxTime = 110f; break;
            case Difficulty.Hard:   lightningMaxQuestions = 20; lightningMaxTime = 60f; break;
        }

        lightningTimeRemaining = lightningMaxTime;
        lightningCounterText.text = $"0 / {lightningMaxQuestions}";
        StartCoroutine(TransitionToNextQuestion());
    }

    private void LeaveAndApplyRewards()
    {
        if (isResultsApplied) return;
        isResultsApplied = true;

        promptPanel.SetActive(false);
        lightningPromptPanel.SetActive(false);

        float damagePerQuestion = 0f;
        switch (currentDifficulty)
        {
            case Difficulty.Easy:   damagePerQuestion = 7f; break;
            case Difficulty.Normal: damagePerQuestion = 5f; break;
            case Difficulty.Hard:   damagePerQuestion = 3f; break;
        }

        float totalDamagePercentage = (damagePerQuestion * currentStreak) + (lightningCorrectCount * 1f);
        int rewardCount = Random.Range(currentStreak * 0, (currentStreak * 1) + 1);
        if (isLightningRound) rewardCount += lightningCorrectCount * 2;

        currentEnemy.ApplyMinigameResult(totalDamagePercentage, rewardCount);

        if (isLightningRound && lightningTimeRemaining > 1f && timeBonusPrefab != null)
        {
            int bonusCount = Mathf.FloorToInt(lightningTimeRemaining / 10f);
            
            for (int i = 0; i < bonusCount; i++)
            {
                Vector3 spawnOffset = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-1.5f, 1.5f), 0f);
                Instantiate(timeBonusPrefab, currentEnemy.transform.position + spawnOffset, Quaternion.identity);
            }
        }

        StartCoroutine(ExitMinigameSequence());
    }

    private void OnContinuePressed()
    {
        PlaySound(continueSound);
        promptPanel.SetActive(false); 
        StartCoroutine(TransitionToNextQuestion());
    }

    private void OnLeavePressed()
    {
        PlaySound(leaveSound);
        promptPanel.SetActive(false); 
        LeaveAndApplyRewards();
    }

    private void PrepareQuestionData()
    {
        promptPanel.SetActive(false);
        lightningPromptPanel.SetActive(false);

        ChapterLibrary activeLibrary = chapterLibraries.Find(lib => lib.subject == currentEnemy.enemySubject);
        if (activeLibrary == null) { StartCoroutine(ExitMinigameSequence()); return; }

        Question q = activeLibrary.GetRandomQuestion(currentDifficulty);
        questionPanel.SetActive(true);
        questionText.text = q.questionText;
        correctAnswerString = q.correctAnswer;

        displayedOptions.Clear();
        displayedOptions.Add(q.correctAnswer);
        foreach (string wa in q.wrongAnswers) displayedOptions.Add(wa);

        for (int i = 0; i < displayedOptions.Count; i++)
        {
            string temp = displayedOptions[i];
            int randomIndex = Random.Range(i, displayedOptions.Count);
            displayedOptions[i] = displayedOptions[randomIndex];
            displayedOptions[randomIndex] = temp;
        }

        for (int i = 0; i < buttonTexts.Length; i++)
        {
            if (i < displayedOptions.Count) { buttonObjects[i].SetActive(true); buttonTexts[i].text = displayedOptions[i]; }
            else buttonObjects[i].SetActive(false);
        }
    }

    private IEnumerator EnterMinigameSequence()
    {
        isTransitioning = true;
        if (BGMManager.Instance != null) BGMManager.Instance.ToggleMinigameDucking(true);

        float elapsed = 0f;
        while (elapsed < 1f)
        {
            elapsed += Time.unscaledDeltaTime * (1f / timeSlowSpeed);
            SetFadeAlpha(elapsed);
            Time.timeScale = Mathf.Lerp(1f, 0.2f, elapsed);
            yield return null;
        }
        // Screen is now entirely black, set timeScale to 0
        Time.timeScale = 0f;
        SetFadeAlpha(1f);
        PrepareQuestionData();
        elapsed = 0f;
        while (elapsed < 1f)
        {
            elapsed += Time.unscaledDeltaTime * fadeSpeed;
            SetFadeAlpha(1f - elapsed);
            yield return null;
        }
        SetFadeAlpha(0f);
        isTransitioning = false;
    }

    private IEnumerator TransitionToNextQuestion()
    {
        isTransitioning = true;
        float elapsed = 0f;
        while (elapsed < 1f)
        {
            elapsed += Time.unscaledDeltaTime * (fadeSpeed * 2f);
            SetFadeAlpha(elapsed);
            yield return null;
        }
        PrepareQuestionData();
        elapsed = 0f;
        while (elapsed < 1f)
        {
            elapsed += Time.unscaledDeltaTime * (fadeSpeed * 2f);
            SetFadeAlpha(1f - elapsed);
            yield return null;
        }
        SetFadeAlpha(0f);
        isTransitioning = false;
    }

    private IEnumerator ExitMinigameSequence()
    {
        isTransitioning = true;
        float elapsed = 0f;
        while (elapsed < 1f)
        {
            elapsed += Time.unscaledDeltaTime * fadeSpeed;
            SetFadeAlpha(elapsed);
            yield return null;
        }
        // Screen is now entirely black, set timeScale to 0.2
        Time.timeScale = 0.2f;

        questionPanel.SetActive(false);
        promptPanel.SetActive(false);
        lightningPromptPanel.SetActive(false);
        lightningUIGroup.SetActive(false);

        // --- RESET LOGOS NO MATTER WHAT ---
        // We do this here because every exit path leads to this Coroutine
        if (currentEnemy != null)
        {
            currentEnemy.ResetLogos();
        }

        if (BGMManager.Instance != null) BGMManager.Instance.ToggleMinigameDucking(false);

        elapsed = 0f;
        while (elapsed < 1f)
        {
            elapsed += Time.unscaledDeltaTime * fadeSpeed;
            SetFadeAlpha(1f - elapsed);
            Time.timeScale = Mathf.Lerp(0.2f, 1f, elapsed);
            yield return null;
        }

        Time.timeScale = 1f;
        SetFadeAlpha(0f);
        isMinigameActive = false;
        currentEnemy = null;
        isTransitioning = false;
        isLightningRound = false;
        isResultsApplied = false; 
    }

    private void EndMinigameFailure()
    {
        isResultsApplied = true; 
        float damagePct = currentDifficulty == Difficulty.Easy ? 5f : (currentDifficulty == Difficulty.Normal ? 10f : 20f);
        if (playerHealth != null) playerHealth.TakeDamagePercentage(damagePct);
        StartCoroutine(ExitMinigameSequence());
    }

    private void PlaySound(AudioClip clip) { if (uiAudioSource != null && clip != null) uiAudioSource.PlayOneShot(clip); }
    private void SetFadeAlpha(float alpha) { if (screenFader != null) { Color c = screenFader.color; c.a = alpha; screenFader.color = c; } }
}