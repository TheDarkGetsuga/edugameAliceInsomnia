using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.UI;

public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance;

    [Header("Fade Settings")]
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration = 1.0f;
    [SerializeField] private float fadeHoldDuration = 1.0f;

    [Header("Time Slow Settings")]
    [SerializeField] private float slowTo = 0.05f;
    [SerializeField] private float timeSlowDuration = 1.0f;

    [Header("Camera Settings (Cinemachine 3.x)")]
    [SerializeField] private CinemachineCamera cinemachineCam;
    [SerializeField] private Transform combatCameraTarget;
    [SerializeField] private float dutchDuringSlow = 15f;
    [SerializeField] private float orthoSizeDuringSlow = 11f;

    [Header("Combat Player Prefab")]
    [SerializeField] private GameObject combatPlayerPrefab;
    [SerializeField] private Transform combatPlayerSpawnPoint;

    [Header("Enemy Spawn Points")]
    [SerializeField] private Transform enemySpawnPoint; // Simplified to one point

    private GameObject spawnedCombatPlayer;
    private GameObject spawnedEnemy;

    private Transform originalCameraTarget;
    private PlayerControlManager playerControlManager;

    // Camera saved state
    private float originalOrthoSize;
    private float originalDutch;
    private float originalDampingX;
    private float originalDampingY;

    [Header("External UI References")]
    [SerializeField] private GameObject worldExplorationUI;
    [SerializeField] private GameObject combatCanvas;
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        playerControlManager = FindAnyObjectByType<PlayerControlManager>();

        if (cinemachineCam != null)
        {
            if (Camera.main != null)
                originalOrthoSize = Camera.main.orthographicSize;

            originalDutch = cinemachineCam.transform.eulerAngles.z;

            var body = cinemachineCam.GetCinemachineComponent(CinemachineCore.Stage.Body)
                       as CinemachinePositionComposer;

            if (body != null)
            {
                originalDampingX = body.Damping.x;
                originalDampingY = body.Damping.y;
            }
        }
    }

    public void StartCombat(GameObject enemyWhoTriggered)
{
    EnemyPatrol patrol = enemyWhoTriggered.GetComponent<EnemyPatrol>();

    if (patrol == null)
    {
        Debug.LogError($"Combat Trigger Error: {enemyWhoTriggered.name} has no EnemyPatrol script!");
        return;
    }

    if (patrol.combatPrefab == null)
    {
        Debug.LogError($"Combat Trigger Error: {enemyWhoTriggered.name} has no combatPrefab assigned in EnemyPatrol!");
        return;
    }

    StartCoroutine(CombatSequenceRoutine(enemyWhoTriggered));
}

    private IEnumerator CombatSequenceRoutine(GameObject triggerEnemy)
    {
        
        playerControlManager.DisableAllControls();
        originalCameraTarget = cinemachineCam.Follow;
        BGMManager.Instance.PlaySong(22);

        yield return StartCoroutine(FadeAndSlow(true));

        Time.timeScale = 1f;
        cinemachineCam.Follow = combatCameraTarget;

        var body = cinemachineCam.GetCinemachineComponent(CinemachineCore.Stage.Body) as CinemachinePositionComposer;
        if (body != null) { body.Damping.x = 0f; body.Damping.y = 0f; }

        if (combatCameraTarget != null)
        {
            cinemachineCam.ForceCameraPosition(combatCameraTarget.position, Quaternion.identity);
        }

        SetCameraDutch(0f);
        SetCameraOrthoSize(9.797454f);

        yield return new WaitForSecondsRealtime(fadeHoldDuration);

        // --- SPAWN PLAYER ---
        spawnedCombatPlayer = Instantiate(combatPlayerPrefab, combatPlayerSpawnPoint.position, Quaternion.identity);
        CombatUnit pUnit = spawnedCombatPlayer.GetComponent<CombatUnit>();

        // --- SPAWN ENEMY ---
        GameObject enemyPrefab = triggerEnemy.GetComponent<EnemyPatrol>().combatPrefab; 
        spawnedEnemy = Instantiate(enemyPrefab, enemySpawnPoint.position, Quaternion.identity);
        CombatUnit eUnit = spawnedEnemy.GetComponent<CombatUnit>();

        yield return StartCoroutine(FadeAndSlow(false));

        if (body != null) { body.Damping.x = originalDampingX; body.Damping.y = originalDampingY; }
        if(worldExplorationUI != null) worldExplorationUI.SetActive(false);
        if(combatCanvas != null) combatCanvas.SetActive(true);
        // --- HAND OFF TO TURN BASED MANAGER ---
        TurnBasedCombatManager.Instance.InitializeBattle(pUnit, eUnit);
    }

    public void EndCombat(bool playerWon)
    {
        StartCoroutine(CombatEndRoutine());
    }

    private IEnumerator CombatEndRoutine()
    {
        if(worldExplorationUI != null) worldExplorationUI.SetActive(true);
        if(combatCanvas != null) combatCanvas.SetActive(false);

        yield return StartCoroutine(FadeAndSlow(true));

        cinemachineCam.Follow = originalCameraTarget;
        SetCameraDutch(0f);
        SetCameraOrthoSize(originalOrthoSize);

        if (spawnedCombatPlayer != null) Destroy(spawnedCombatPlayer);
        if (spawnedEnemy != null) Destroy(spawnedEnemy);

        yield return StartCoroutine(FadeAndSlow(false));
        playerControlManager.EnableAllControls();
    }

    private IEnumerator FadeAndSlow(bool fadeToBlack)
    {
        float startAlpha = fadeToBlack ? 0f : 1f;
        float endAlpha = fadeToBlack ? 1f : 0f;
        float startTimeScale = fadeToBlack ? 1f : slowTo;
        float endTimeScale = fadeToBlack ? slowTo : 1f;
        float startDutch = fadeToBlack ? 0f : dutchDuringSlow;
        float endDutch = fadeToBlack ? dutchDuringSlow : 0f;
        float startOrtho = fadeToBlack ? originalOrthoSize : orthoSizeDuringSlow;
        float endOrtho = fadeToBlack ? orthoSizeDuringSlow : originalOrthoSize;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / fadeDuration;
            fadeImage.color = new Color(0, 0, 0, Mathf.Lerp(startAlpha, endAlpha, t));
            Time.timeScale = Mathf.Lerp(startTimeScale, endTimeScale, t);
            SetCameraDutch(Mathf.Lerp(startDutch, endDutch, t));
            SetCameraOrthoSize(Mathf.Lerp(startOrtho, endOrtho, t));
            yield return null;
        }
    }

    private void SetCameraOrthoSize(float size) { if (Camera.main != null) Camera.main.orthographicSize = size; }
    private void SetCameraDutch(float angle) {
        if (cinemachineCam != null) cinemachineCam.transform.eulerAngles = new Vector3(0,0,angle);
    }
}