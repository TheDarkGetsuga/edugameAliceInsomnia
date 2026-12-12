using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;

public class CombatUIManager : MonoBehaviour
{
    [Header("Main Panels")]
    public GameObject actionMenu;
    public GameObject difficultyMenu;
    public GameObject questionPanel;
    public GameObject skillSelector;
    public GameObject itemSelector;

    [Header("Action Menu Sections")]
    public GameObject combatOptions;
    public GameObject reactionOptions;

    [Header("Dynamic Lists")]
    public Transform skillContentArea;
    public Transform itemContentArea;
    public GameObject listButtonPrefab;

    [Header("Status Elements")]
    public TextMeshProUGUI nameLabel;
    public TextMeshProUGUI healthLabel;
    public TextMeshProUGUI shieldLabel;
    public TextMeshProUGUI turnLabel;
    public TextMeshProUGUI subjectLabel;
    public Image manaImage;
    public Sprite[] manaSprites;

    [Header("Question Elements")]
    public TextMeshProUGUI questionText;
    public Button[] answerButtons;
    public Image timerImage;

    private Action<bool> onQuestionFinished;
    private float timer;

    public void OpenPanel(GameObject panelToOpen)
    {
        actionMenu.SetActive(panelToOpen == actionMenu);
        difficultyMenu.SetActive(panelToOpen == difficultyMenu);
        questionPanel.SetActive(panelToOpen == questionPanel);
        skillSelector.SetActive(panelToOpen == skillSelector);
        itemSelector.SetActive(panelToOpen == itemSelector);
    }

    public void PopulateSkillList(List<SkillSO> skills, Action<string> onSelected)
    {
        foreach (Transform child in skillContentArea) Destroy(child.gameObject);

        foreach (var skill in skills)
        {
            GameObject btnObj = Instantiate(listButtonPrefab, skillContentArea);
            var script = btnObj.GetComponent<CombatListButton>();
            script.labelText.text = skill.skillName;
            script.amountText.text = $"Cost: {skill.manaCost}";
            script.button.onClick.AddListener(() => onSelected(skill.skillID));
        }
    }

    public void PopulateItemList(IReadOnlyDictionary<string, int> inventory, List<ItemSO> database, Action<string> onSelected)
    {
        foreach (Transform child in itemContentArea) Destroy(child.gameObject);

        foreach (var kvp in inventory)
        {
            ItemSO data = database.Find(x => x.itemID == kvp.Key);
            if (data == null) continue;

            GameObject btnObj = Instantiate(listButtonPrefab, itemContentArea);
            var script = btnObj.GetComponent<CombatListButton>();
            script.labelText.text = data.displayName;
            script.amountText.text = $"x{kvp.Value}";
            script.button.onClick.AddListener(() => onSelected(data.itemID));
        }
    }

    public void UpdateStatus(CombatUnit unit, bool isPlayerTurn)
    {
        nameLabel.text = unit.unitName;
        healthLabel.text = $"Health: {Mathf.CeilToInt(unit.currentHP)}/{unit.maxHP}";
        shieldLabel.text = $"Shield: {Mathf.CeilToInt(unit.currentShield)}/{unit.maxShield}";
        turnLabel.text = unit.unitName;

        if (isPlayerTurn)
        {
            int m = Mathf.Clamp(unit.currentMana, 0, 5);
            if (manaSprites.Length > m) manaImage.sprite = manaSprites[m];
        }
    }

    public void SetSubjectText(string subjectName) => subjectLabel.text = $"Subject: {subjectName}";

    public void ShowQuestion(Question q, float timeLimit, Action<bool> callback)
    {
        OpenPanel(questionPanel);
        questionText.text = q.questionText;
        onQuestionFinished = callback;

        List<string> allAnswers = new List<string>(q.wrongAnswers);
        allAnswers.Add(q.correctAnswer);
        Shuffle(allAnswers);

        for (int i = 0; i < answerButtons.Length; i++)
        {
            int index = i;
            answerButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = allAnswers[i];
            answerButtons[i].onClick.RemoveAllListeners();
            answerButtons[i].onClick.AddListener(() => FinishQuestion(allAnswers[index] == q.correctAnswer));
        }

        if (timeLimit > 0) StartCoroutine(QuestionTimer(timeLimit));
        else timerImage.gameObject.SetActive(false);
    }

    private System.Collections.IEnumerator QuestionTimer(float limit)
    {
        timerImage.gameObject.SetActive(true);
        timer = limit;
        while (timer > 0)
        {
            timer -= Time.unscaledDeltaTime;
            timerImage.fillAmount = 1.0f - (timer / limit);
            yield return null;
        }
        FinishQuestion(false);
    }

    void FinishQuestion(bool success)
    {
        StopAllCoroutines();
        onQuestionFinished?.Invoke(success);
    }

    void Shuffle<T>(List<T> list) {
        for (int i = 0; i < list.Count; i++) {
            T temp = list[i];
            int randomIndex = UnityEngine.Random.Range(i, list.Count);
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }
}