using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;

public class QuestionImporter : EditorWindow
{
    [MenuItem("Tools/Import Questions")]
    public static void ShowWindow() => GetWindow<QuestionImporter>("Importer");

    private string jsonPath = "Assets/Questions.json";
    private ChapterLibrary targetLibrary;

    [System.Serializable]
    public class JsonQuestion
    {
        public string questionText;
        public string correctAnswer;
        public string[] wrongAnswers;
        public string difficulty;
    }

    [System.Serializable]
    private class JsonQuestionList { public List<JsonQuestion> questions; }

    void OnGUI()
    {
        GUILayout.Label("Bulk Question Importer (Fixed Difficulty & Newlines)", EditorStyles.boldLabel);
        targetLibrary = (ChapterLibrary)EditorGUILayout.ObjectField("Target Library", targetLibrary, typeof(ChapterLibrary), false);
        
        if (GUILayout.Button("Import from JSON"))
        {
            Import();
        }
    }

    void Import()
    {
        if (targetLibrary == null)
        {
            Debug.LogError("Please assign a Target Library first!");
            return;
        }

        if (!File.Exists(jsonPath))
        {
            Debug.LogError("JSON file not found at " + jsonPath);
            return;
        }

        string jsonContent = File.ReadAllText(jsonPath);
        JsonQuestionList wrapper = JsonUtility.FromJson<JsonQuestionList>("{\"questions\":" + jsonContent + "}");

        Undo.RecordObject(targetLibrary, "Imported Questions");

        foreach (var jsonQ in wrapper.questions)
        {
            Question newQ = new Question();
            
            newQ.questionText = jsonQ.questionText.Replace("[BR]", System.Environment.NewLine);
            
            newQ.correctAnswer = jsonQ.correctAnswer;
            newQ.wrongAnswers = jsonQ.wrongAnswers;

            if (System.Enum.TryParse(jsonQ.difficulty, true, out Difficulty parsedDiff))
            {
                newQ.difficulty = parsedDiff;
            }
            else
            {
                Debug.LogWarning($"Could not parse difficulty '{jsonQ.difficulty}'. Defaulting to Easy.");
                newQ.difficulty = Difficulty.Easy;
            }

            targetLibrary.questions.Add(newQ);
        }
        
        EditorUtility.SetDirty(targetLibrary);
        AssetDatabase.SaveAssets();
        Debug.Log($"Successfully imported {wrapper.questions.Count} questions!");
    }
}