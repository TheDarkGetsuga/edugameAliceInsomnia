using UnityEngine;
using UnityEngine.Rendering.Universal;

public class AirResetPickup : MonoBehaviour
{
    public float cooldownTime = 2f;
    public Light2D glowLight;
    public AudioClip resetSound;
    [Range(0f, 1f)] public float soundVolume = 1f;
    public float soundMaxDistance = 100f;
    public GameObject resetVFXPrefab;

    private bool isActive = true;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActive) return;

        PlayerMovement2D player = other.GetComponent<PlayerMovement2D>();
        if (player != null)
        {
            player.ResetAirActions();
            if (resetSound != null)
            {
                Play3DSoundAtPoint(resetSound, transform.position, soundVolume, soundMaxDistance);
            }
            if (resetVFXPrefab != null)
            {
                Instantiate(resetVFXPrefab, transform.position, Quaternion.identity);
            }

            StartCoroutine(CooldownRoutine());
        }
    }

    private System.Collections.IEnumerator CooldownRoutine()
    {
        isActive = false;
        if (glowLight != null) glowLight.enabled = false;

        yield return new WaitForSeconds(cooldownTime);

        isActive = true;
        if (glowLight != null) glowLight.enabled = true;
    }
    private void Play3DSoundAtPoint(AudioClip clip, Vector3 position, float volume, float maxDistance = 50f)
    {
        if (clip == null) return;

        GameObject tempGO = new GameObject("TempAudio");
        tempGO.transform.position = position;

        AudioSource aSource = tempGO.AddComponent<AudioSource>();
        aSource.clip = clip;
        aSource.volume = volume;
        aSource.spatialBlend = 1f;
        aSource.maxDistance = maxDistance;
        aSource.rolloffMode = AudioRolloffMode.Linear;
        aSource.minDistance = 1f;
        aSource.pitch = Time.timeScale;

        aSource.Play();
        Destroy(tempGO, clip.length / Mathf.Max(aSource.pitch, 0.01f));
    }
}
