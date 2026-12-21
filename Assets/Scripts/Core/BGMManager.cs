using UnityEngine;
using UnityEngine.SceneManagement;

public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance { get; private set; }

    private const string MenuMusic = "Audio/BGM/tale of rythm village master";
    [Header("Nhạc nền")]
    [SerializeField] private AudioClip bgmClip;
    [SerializeField] [Range(0f, 1f)] private float baseVolume = 1f;
    [SerializeField] private string rhythmSceneName = "RhythmScene";

    private AudioSource bgmSource;
    private AudioClip menuClip;
    private float sceneGain;
    private bool isPaused;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
    }

    private void OnEnable()
    {
        if (Instance == this)
            SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        HandleScene(SceneManager.GetActiveScene().name);
    }

    private void Update()
    {
        if (bgmSource)
            bgmSource.volume = Mathf.Clamp01(SettingsManager.Current.musicVolume * baseVolume * sceneGain);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) HandleScene(scene.name);
    }

    private void HandleScene(string sceneName)
    {
        if (!bgmSource) return;
        if (sceneName == rhythmSceneName)
        {
            PauseBGM();
            return;
        }

        AudioClip next = bgmClip;
        if (sceneName == "TitleScene")
        {
            if (!menuClip) menuClip = Resources.Load<AudioClip>(MenuMusic);
            if (menuClip) next = menuClip;
        }

        // Only restart when the track changes. Resume the village after a battle.
        if (bgmSource.clip != next)
        {
            bgmSource.Stop();
            bgmSource.clip = next;
            isPaused = false;
        }
        if (!next) return;
        sceneGain = sceneName == "VillageScene" ? .44f : .68f;
        bgmSource.volume = Mathf.Clamp01(SettingsManager.Current.musicVolume * baseVolume * sceneGain);
        if (isPaused)
        {
            bgmSource.UnPause();
            isPaused = false;
        }
        else if (!bgmSource.isPlaying)
        {
            bgmSource.Play();
        }
    }

    public void PlayBGM()
    {
        HandleScene(SceneManager.GetActiveScene().name);
    }

    public void PauseBGM()
    {
        if (bgmSource != null && bgmSource.isPlaying)
        {
            bgmSource.Pause();
            isPaused = true;
        }
    }
}
