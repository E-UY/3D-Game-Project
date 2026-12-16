using UnityEngine;

// Owns the game's looping music and the volume settings exposed by the menus.
// The clip is loaded from Resources so the runtime-built scene does not need
// a hand-authored AudioSource reference.
public class MusicManager : MonoBehaviour
{
    public const string MusicCredit = "Karl Casey @ White Bat Audio";

    private const string MusicResourcePath = "Audio/Vigilante";
    private const string MasterVolumeKey = "VectorRun.MasterVolume";
    private const string MusicVolumeKey = "VectorRun.MusicVolume";

    public static MusicManager Instance { get; private set; }

    public float MasterVolume => masterVolume;
    public float MusicVolume => musicVolume;

    private AudioSource musicSource;
    private float masterVolume;
    private float musicVolume;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, 1f));
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 0.45f));
        AudioListener.volume = masterVolume;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.name = "LoopingMusic";
        musicSource.clip = Resources.Load<AudioClip>(MusicResourcePath);
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.volume = musicVolume;

        // Keep the soundtrack playing when game sounds are paused
        // (pause menu, photo mode, win screen).
        musicSource.ignoreListenerPause = true;
    }

    private void Start()
    {
        if (musicSource != null && musicSource.clip != null)
            musicSource.Play();
    }

    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        AudioListener.volume = masterVolume;
        PlayerPrefs.SetFloat(MasterVolumeKey, masterVolume);
        PlayerPrefs.Save();
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);

        if (musicSource != null)
            musicSource.volume = musicVolume;

        PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        AudioListener.volume = 1f;
        Instance = null;
    }
}
