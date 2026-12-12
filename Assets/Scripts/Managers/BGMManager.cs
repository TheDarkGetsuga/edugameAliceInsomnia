using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class BGMManager : MonoBehaviour
{
    public List<AudioClip> songs = new List<AudioClip>();
    public float crossfadeDuration = 1.5f;
    public float maxVolume = 1f;

    private AudioSource sourceA;
    private AudioSource sourceB;
    private AudioSource activeSource;
    private AudioSource inactiveSource;

    private Coroutine crossfadeCoroutine;
    private Coroutine volumeCoroutine;

    public int currentSongId = -1;
    private bool currentLoopState = true;

    // Volume tracking for Minigame Ducking
    private float originalMaxVolume;
    private bool isDucking = false;

    // Hub State variables
    public int explorationSongId = -1;
    public int currentCombatSongId = -1;
    public bool loopExploration = true;
    private int aggroCount = 0;
    
    private int pausedExplorationId = -1;
    private float pausedTime = 0f;

    public bool IsInCombat => aggroCount > 0;

    public static BGMManager Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        originalMaxVolume = maxVolume;

        sourceA = gameObject.AddComponent<AudioSource>();
        sourceB = gameObject.AddComponent<AudioSource>();

        activeSource = sourceA;
        inactiveSource = sourceB;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // --- Minigame Volume Logic ---
    public void ToggleMinigameDucking(bool active)
    {
        if (active == isDucking) return;
        isDucking = active;

        if (volumeCoroutine != null) StopCoroutine(volumeCoroutine);
        
        float targetVolume = active ? Mathf.Min(maxVolume, 0.2f) : originalMaxVolume;
        // If current maxVolume is already lower than 20%, we don't duck further, 
        // but we still want to store the state to return to originalMaxVolume later.
        if (active && maxVolume <= 0.2f) targetVolume = maxVolume; 

        volumeCoroutine = StartCoroutine(FadeMaxVolume(targetVolume));
    }

    IEnumerator FadeMaxVolume(float target)
    {
        float startVol = maxVolume;
        float elapsed = 0f;
        float duration = 1.0f; // Speed of the volume fade

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            maxVolume = Mathf.Lerp(startVol, target, elapsed / duration);
            // Sync active source volume to the new maxVolume ceiling
            activeSource.volume = maxVolume; 
            yield return null;
        }
        maxVolume = target;
        activeSource.volume = maxVolume;
    }

    // --- Existing BGM Logic ---
    public void SetAreaTheme(int exploreId, int combatId, bool loop)
    {
        explorationSongId = exploreId;
        currentCombatSongId = combatId;
        loopExploration = loop;

        if (!IsInCombat) PlaySong(exploreId, loop);
        else if (combatId >= 0 && currentSongId != combatId) PlayCombatSong(combatId);
    }

    public void AddAggro()
    {
        aggroCount++;
        if (aggroCount == 1 && currentCombatSongId >= 0) PlayCombatSong(currentCombatSongId);
    }

    public void RemoveAggro()
    {
        aggroCount--;
        if (aggroCount <= 0)
        {
            aggroCount = 0;
            if (explorationSongId >= 0) ResumeExplorationSong(explorationSongId, loopExploration);
        }
    }

    public void PlaySong(int id, bool loop = true, float startTime = 0f)
    {
        if (id < 0 || id >= songs.Count) return;
        if (id == currentSongId && activeSource.isPlaying) return;

        currentSongId = id;
        currentLoopState = loop;

        if (crossfadeCoroutine != null) StopCoroutine(crossfadeCoroutine);
        crossfadeCoroutine = StartCoroutine(CrossfadeToSong(songs[id], loop, startTime));
    }

    public void PlayCombatSong(int combatId)
    {
        if (combatId < 0 || combatId >= songs.Count) return;
        pausedExplorationId = currentSongId;
        pausedTime = activeSource.time;
        PlaySong(combatId, true);
    }

    public void ResumeExplorationSong(int explorationId, bool loop)
    {
        if (pausedExplorationId < 0) { PlaySong(explorationId, loop); return; }
        PlaySong(explorationId, loop, pausedTime);
        pausedExplorationId = -1;
    }

    IEnumerator CrossfadeToSong(AudioClip clip, bool loop, float startTime = 0f)
    {
        inactiveSource.clip = clip;
        inactiveSource.loop = loop;
        inactiveSource.time = startTime;
        inactiveSource.volume = 0f;
        inactiveSource.Play();

        float t = 0f;
        while (t < crossfadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float alpha = t / crossfadeDuration;

            activeSource.volume = Mathf.Lerp(maxVolume, 0f, alpha);
            inactiveSource.volume = Mathf.Lerp(0f, maxVolume, alpha);
            yield return null;
        }

        activeSource.Stop();
        AudioSource temp = activeSource;
        activeSource = inactiveSource;
        inactiveSource = temp;

        activeSource.volume = maxVolume;
        crossfadeCoroutine = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        currentSongId = -1;
        explorationSongId = -1;
        aggroCount = 0;
    }
}