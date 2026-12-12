using UnityEngine;

public class RespawnAnchor : MonoBehaviour
{
    [SerializeField] private bool useTriggerCenter = true;
    [SerializeField] private Vector3 customOffset;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerHealth health = other.GetComponent<PlayerHealth>();
            if (health != null)
            {
                Vector3 spawnPos = useTriggerCenter ? transform.position : transform.position + customOffset;
                health.SetRespawnPoint(spawnPos);
            }
        }
    }
}