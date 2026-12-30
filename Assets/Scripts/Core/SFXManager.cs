using UnityEngine;
// gắn trực tiếp lên object GameBootstrap ở TitleScene (tồn tại xuyên suốt cả 3 Scene,
// tự động đọc SettingsManager.Current.sfxVolume). Clip nào chưa có âm thanh thật cứ để trống — code tự bỏ qua, không báo lỗi.

public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [Header("Âm Thanh UI")]
    [SerializeField] private AudioClip sfxClick;

    [Header("Âm Thanh Màn Rhythm")]
    [SerializeField] private AudioClip sfxPerfect;
    [SerializeField] private AudioClip sfxGood;
    [SerializeField] private AudioClip sfxMiss;
    [SerializeField] private AudioClip sfxTrap;
    [SerializeField] private AudioClip sfxFever;

    [Header("Âm Thanh Kết Quả & Thưởng")]
    [SerializeField] private AudioClip sfxStagePass;
    [SerializeField] private AudioClip sfxStageFail;
    [SerializeField] private AudioClip sfxRewardUnlock;

    private AudioSource sfxSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
    }

    private void Play(AudioClip clip, bool key = false)
    {
        if (clip == null || sfxSource == null) return;
        var settings = SettingsManager.Current;
        float vol = Mathf.Clamp01(key ? settings.keyVolume : settings.sfxVolume);
        if (vol <= 0.001f) return;
        sfxSource.PlayOneShot(clip, vol);
    }

    public void PlayClick() => Play(sfxClick);
    public void PlayPerfect() => Play(sfxPerfect, true);
    public void PlayGood() => Play(sfxGood, true);
    public void PlayMiss() => Play(sfxMiss, true);
    public void PlayTrap() => Play(sfxTrap, true);
    public void PlayFever() => Play(sfxFever);
    public void PlayStagePass() => Play(sfxStagePass);
    public void PlayStageFail() => Play(sfxStageFail);
    public void PlayRewardUnlock() => Play(sfxRewardUnlock);
}