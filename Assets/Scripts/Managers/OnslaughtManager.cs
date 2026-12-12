using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class OnslaughtManager : MonoBehaviour
{
    [Header("Spawn Setup")]
    [Tooltip("Assign the GameObjects whose positions will be used as spawn slots.")]
    public List<Transform> spawnPoints;
    [Tooltip("Assign your Enemy prefabs here. Make sure they have the EnemyController script.")]
    public List<GameObject> enemyPrefabs;

    [Header("Wave Settings")]
    public int startingEnemyCount = 3;
    [Tooltip("How many extra enemies are added to the total wave count every 2 waves.")]
    public int enemyIncreaseEveryTwoWaves = 2;

    [Header("Arena References")]
    [Tooltip("The sword object the player interacts with to start the next wave.")]
    public GameObject burningSword; 
    [Tooltip("How close the player needs to be to the sword to interact.")]
    public float swordInteractionRange = 2.5f;

    // State tracking
    private bool isOnslaughtActive = false;
    private bool isWaitingForSword = false;
    private int currentWave = 1;
    private Transform playerTransform;
    
    private int totalEnemiesToSpawnThisWave;
    private int enemiesSpawnedThisWave;
    private List<GameObject> activeEnemies = new List<GameObject>();

    private void Start()
    {
        if (burningSword != null)
            burningSword.SetActive(false); 

        // Cache the player transform
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) playerTransform = p.transform;
    }

    private void Update()
    {
        // Handle Sword Interaction Input
        if (isWaitingForSword && burningSword != null && burningSword.activeInHierarchy)
        {
            float distanceToSword = Vector2.Distance(playerTransform.position, burningSword.transform.position);
            
            if (distanceToSword <= swordInteractionRange)
            {
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F))
                {
                    Debug.Log("Sword Interacted! Starting next wave.");
                    InteractWithSword();
                }
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Check for player entering the main area trigger to start the game mode
        if (!isOnslaughtActive && collision.CompareTag("Player"))
        {
            Debug.Log("Player entered Onslaught Trigger.");
            StartOnslaught();
        }
    }

    private void StartOnslaught()
    {
        isOnslaughtActive = true;
        currentWave = 1;
        StartCoroutine(WaveRoutine());
    }

    private void InteractWithSword()
    {
        isWaitingForSword = false;
        burningSword.SetActive(false);
        currentWave++;
        StartCoroutine(WaveRoutine());
    }

    private IEnumerator WaveRoutine()
    {
        int scalingFactor = (currentWave - 1) / 2; 
        totalEnemiesToSpawnThisWave = startingEnemyCount + (scalingFactor * enemyIncreaseEveryTwoWaves);
        enemiesSpawnedThisWave = 0;

        while (enemiesSpawnedThisWave < totalEnemiesToSpawnThisWave || activeEnemies.Count > 0)
        {
            activeEnemies.RemoveAll(enemy => 
            {
                if (enemy == null) return true;
                EnemyController ec = enemy.GetComponent<EnemyController>();
                return ec != null && ec.isDead;
            });

            if (enemiesSpawnedThisWave < totalEnemiesToSpawnThisWave && activeEnemies.Count < spawnPoints.Count)
            {
                SpawnEnemy();
            }

            yield return new WaitForSeconds(0.5f);
        }

        Debug.Log("Wave " + currentWave + " Cleared! Waiting for sword interaction.");
        isWaitingForSword = true;
        
        if (burningSword != null)
        {
            burningSword.SetActive(true);
        }
    }

    private void SpawnEnemy()
    {
        Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Count)];
        GameObject prefabToSpawn = enemyPrefabs[Random.Range(0, enemyPrefabs.Count)];

        GameObject newEnemy = Instantiate(prefabToSpawn, spawnPoint.position, Quaternion.identity);
        activeEnemies.Add(newEnemy);
        enemiesSpawnedThisWave++;

        EnemyController controller = newEnemy.GetComponent<EnemyController>();
        if (controller != null)
        {
            controller.enemyDifficulty = GetRandomizedDifficulty(currentWave);
            controller.enemySubject = GetRandomizedSubject(currentWave);
        }
    }

    private Difficulty GetRandomizedDifficulty(int wave)
    {
        int waveTier = (wave - 1) / 2; 
        float rand = Random.value;

        switch (waveTier)
        {
            case 0: return rand < 0.8f ? Difficulty.Easy : Difficulty.Normal;
            case 1: 
                if (rand < 0.4f) return Difficulty.Easy;
                if (rand < 0.9f) return Difficulty.Normal;
                return Difficulty.Hard;
            case 2:
                if (rand < 0.1f) return Difficulty.Easy;
                if (rand < 0.7f) return Difficulty.Normal;
                return Difficulty.Hard;
            default: return rand < 0.2f ? Difficulty.Normal : Difficulty.Hard;
        }
    }

    private Subject GetRandomizedSubject(int wave)
    {
        int waveTier = (wave - 1) / 2;
        int maxSubjectIndex = Mathf.Clamp(1 + (waveTier * 2), 0, 12); 
        int randomSubjectIndex = Random.Range(0, maxSubjectIndex + 1);
        return (Subject)randomSubjectIndex;
    }
}