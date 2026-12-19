using UnityEngine;
using UnityEngine.SceneManagement;

public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance { get; private set; }

    // Chỉ dùng một clip để giữ nhạc nền xuyên suốt các cảnh.
    [Header("Nhạc nền")]
    [SerializeField] private AudioClip bgmClip;
    [SerializeField] [Range(0f, 1f)] private float baseVolume = 1f;
    [SerializeField] private string rhythmSceneName = "RhythmScene";

    private AudioSource bgmSource;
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
        if (bgmSource == null) return;

        var settings = SettingsManager.Current;
        if (settings != null)
            bgmSource.volume = Mathf.Clamp01(settings.musicVolume * baseVolume);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HandleScene(scene.name);
    }

    private void HandleScene(string sceneName)
    {
        if (bgmClip == null || bgmSource == null) return;

        if (sceneName == rhythmSceneName)
        {
            PauseBGM();
            return;
        }

        if (isPaused)
        {
            bgmSource.UnPause();
            isPaused = false;
        }
        else if (!bgmSource.isPlaying)
        {
            bgmSource.clip = bgmClip;
            bgmSource.Play();
        }
    }

    public void PlayBGM()
    {
        if (bgmClip == null || bgmSource == null) return;

        if (isPaused)
        {
            bgmSource.UnPause();
            isPaused = false;
        }
        else if (!bgmSource.isPlaying)
        {
            bgmSource.clip = bgmClip;
            bgmSource.Play();
        }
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
