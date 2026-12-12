using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SoulSpawner : MonoBehaviour
{
    public enum TriggerType
    {
        Touch,
        TestKey,
        OnDestroy
    }

    public enum PostSpawnAction
    {
        Destroy,
        Cooldown
    }

    [Header("Soul Settings")]
    [SerializeField] private List<GameObject> soulPrefabs = new List<GameObject>();
    [SerializeField] private int minSoulsToSpawn = 1;
    [SerializeField] private int maxSoulsToSpawn = 3;
    [SerializeField] private float spawnRadius = 1f;
    [SerializeField] private float spawnDelay = 0.1f;

    [Header("Trigger Settings")]
    [SerializeField] private TriggerType triggerType = TriggerType.Touch;
    [SerializeField] private KeyCode testSpawnKey = KeyCode.T;

    [Header("Post-Spawn Settings")]
    [SerializeField] private PostSpawnAction postSpawnAction = PostSpawnAction.Destroy;
    [SerializeField] private float cooldownTime = 5f;

    [Header("Testing")]
    [SerializeField] private bool spawnOnStart = false;

    private bool isOnCooldown = false;
    private Renderer[] renderers;
    private Collider[] colliders3D;
    private Collider2D[] colliders2D;

    private void Start()
    {
        renderers   = GetComponentsInChildren<Renderer>(true);
        colliders3D = GetComponentsInChildren<Collider>(true);
        colliders2D = GetComponentsInChildren<Collider2D>(true);

        if (spawnOnStart)
        {
            TriggerSpawn();
        }
    }

    // -------- 3D trigger ----------
    private void OnTriggerEnter(Collider other)
    {
        if (triggerType == TriggerType.Touch && !isOnCooldown && IsPlayer3D(other))
        {
            TriggerSpawn();
        }
    }

    // -------- 2D trigger ----------
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggerType == TriggerType.Touch && !isOnCooldown && IsPlayer2D(other))
        {
            TriggerSpawn();
        }
    }

    private bool IsPlayer3D(Collider other)
    {
        if (other == null) return false;
        if (other.CompareTag("Player")) return true;
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")) return true;
        if (other.transform != null && other.transform.root != null && other.transform.root.CompareTag("Player")) return true;
        return false;
    }

    private bool IsPlayer2D(Collider2D other)
    {
        if (other == null) return false;
        if (other.CompareTag("Player")) return true;
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")) return true;
        if (other.transform != null && other.transform.root != null && other.transform.root.CompareTag("Player")) return true;
        return false;
    }

    private void OnDestroy()
    {
        if (triggerType == TriggerType.OnDestroy && Application.isPlaying)
        {
            StartCoroutine(SpawnSoulsRoutine(transform.position));
        }
    }

    private void TriggerSpawn()
    {
        StartCoroutine(SpawnSoulsRoutine(transform.position));

        switch (postSpawnAction)
        {
            case PostSpawnAction.Destroy:
                Destroy(gameObject);
                break;

            case PostSpawnAction.Cooldown:
                StartCoroutine(CooldownRoutine());
                break;
        }
    }

    public void SpawnSouls()
    {
        StartCoroutine(SpawnSoulsRoutine(transform.position));
    }

    public void SpawnSouls(Vector3 position)
    {
        StartCoroutine(SpawnSoulsRoutine(position));
    }

    private IEnumerator SpawnSoulsRoutine(Vector3 position)
    {
        if (soulPrefabs == null || soulPrefabs.Count == 0)
        {
            Debug.LogWarning("SoulSpawner: No soul prefabs assigned!");
            yield break;
        }

        int soulCount = Mathf.Max(0, Random.Range(minSoulsToSpawn, maxSoulsToSpawn + 1));

        for (int i = 0; i < soulCount; i++)
        {
            Vector3 spawnPos = position + (Vector3)Random.insideUnitCircle * spawnRadius;

            GameObject randomSoulPrefab = soulPrefabs[Random.Range(0, soulPrefabs.Count)];
            GameObject soul = SoulObject.SpawnSoul(spawnPos, randomSoulPrefab);
            if (i < soulCount - 1 && spawnDelay > 0f)
                yield return new WaitForSeconds(spawnDelay);
        }
    }

    private IEnumerator CooldownRoutine()
    {
        isOnCooldown = true;
        SetObjectVisibility(false);
        yield return new WaitForSeconds(cooldownTime);
        SetObjectVisibility(true);
        isOnCooldown = false;
    }

    private void SetObjectVisibility(bool visible)
    {
        if (renderers != null)
        {
            foreach (var r in renderers)
                if (r != null) r.enabled = visible;
        }

        if (colliders3D != null)
        {
            foreach (var c in colliders3D)
                if (c != null) c.enabled = visible;
        }

        if (colliders2D != null)
        {
            foreach (var c2d in colliders2D)
                if (c2d != null) c2d.enabled = visible;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}
