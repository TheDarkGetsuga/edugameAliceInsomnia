using System.Collections;
using UnityEngine;

public class CutsceneManager : MonoBehaviour
{
    public static CutsceneManager Instance;

    private bool cutsceneActive;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void StartCutscene(DialogueContainer dialogue)
    {
        if (cutsceneActive) return;

        cutsceneActive = true;
        PlayerControlManager.Instance.DisableAllControls();

        DialogueManager.Instance.StartDialogue(dialogue);

        StartCoroutine(WaitForDialogueToEnd());
    }

    private IEnumerator WaitForDialogueToEnd()
    {
        yield return new WaitUntil(() => !DialogueManager.Instance.IsDialogueActive);

        PlayerControlManager.Instance.EnableAllControls();
        cutsceneActive = false;
    }

    public void ForceEndCutscene()
    {
        if (!cutsceneActive) return;

        DialogueManager.Instance.ForceEndDialogue();
        PlayerControlManager.Instance.EnableAllControls();
        cutsceneActive = false;
    }
}
