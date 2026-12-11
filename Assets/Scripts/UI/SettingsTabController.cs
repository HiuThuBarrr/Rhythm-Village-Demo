using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SettingsTabController : MonoBehaviour
{
    [Header("Thanh Trượt Âm Lượng")]
    [SerializeField] private Slider sliderMaster;
    [SerializeField] private TextMeshProUGUI txtMasterPercent;
    [SerializeField] private Slider sliderMusic;
    [SerializeField] private TextMeshProUGUI txtMusicPercent;
    [SerializeField] private Slider sliderSfx;
    [SerializeField] private TextMeshProUGUI txtSfxPercent;

    [Header("Độ Lệch Âm Thanh (ms)")]
    [SerializeField] private Button btnOffsetMinus;
    [SerializeField] private Button btnOffsetPlus;
    [SerializeField] private TextMeshProUGUI txtOffsetValue;

    [Header("Giảm Rung & Chớp Sáng")]
    [SerializeField] private Button btnToggleShake;
    [SerializeField] private TextMeshProUGUI txtToggleShake;

    [Header("Nút Xong (Lưu Cài Đặt)")]
    [SerializeField] private Button btnDone;
    [Tooltip("Để trống nếu tự tắt chính nó; kéo SettingsBackdrop_Title vào đây nếu có bọc nền ngoài")]
    [SerializeField] private GameObject customCloseTarget;

    private void Awake()
    {
        if (sliderMaster != null) sliderMaster.onValueChanged.AddListener(v =>
        {
            SettingsManager.Current.masterVolume = v;
            AudioListener.volume = v;
            if (txtMasterPercent != null) txtMasterPercent.text = $"{Mathf.RoundToInt(v * 100)}%";
        });

        if (sliderMusic != null) sliderMusic.onValueChanged.AddListener(v =>
        {
            SettingsManager.Current.musicVolume = v;
            if (txtMusicPercent != null) txtMusicPercent.text = $"{Mathf.RoundToInt(v * 100)}%";
        });

        if (sliderSfx != null) sliderSfx.onValueChanged.AddListener(v =>
        {
            SettingsManager.Current.sfxVolume = v;
            if (txtSfxPercent != null) txtSfxPercent.text = $"{Mathf.RoundToInt(v * 100)}%";
        });

        if (btnOffsetMinus != null) btnOffsetMinus.onClick.AddListener(() => ChangeOffset(-5f));
        if (btnOffsetPlus != null) btnOffsetPlus.onClick.AddListener(() => ChangeOffset(5f));
        if (btnToggleShake != null) btnToggleShake.onClick.AddListener(ToggleShake);
        if (btnDone != null) btnDone.onClick.AddListener(OnDoneClicked);
    }

    public void RefreshUI()
    {
        var s = SettingsManager.Current;
        if (sliderMaster != null) sliderMaster.SetValueWithoutNotify(s.masterVolume);
        if (txtMasterPercent != null) txtMasterPercent.text = $"{Mathf.RoundToInt(s.masterVolume * 100)}%";

        if (sliderMusic != null) sliderMusic.SetValueWithoutNotify(s.musicVolume);
        if (txtMusicPercent != null) txtMusicPercent.text = $"{Mathf.RoundToInt(s.musicVolume * 100)}%";

        if (sliderSfx != null) sliderSfx.SetValueWithoutNotify(s.sfxVolume);
        if (txtSfxPercent != null) txtSfxPercent.text = $"{Mathf.RoundToInt(s.sfxVolume * 100)}%";

        if (txtOffsetValue != null) txtOffsetValue.text = $"{Mathf.RoundToInt(s.audioOffsetMs)} ms";
        if (txtToggleShake != null) txtToggleShake.text = s.reduceShakeAndFlash ? "BẬT" : "TẮT";
    }

    private void ChangeOffset(float delta)
    {
        SettingsManager.Current.audioOffsetMs = Mathf.Clamp(SettingsManager.Current.audioOffsetMs + delta, -250f, 250f);
        if (txtOffsetValue != null) txtOffsetValue.text = $"{Mathf.RoundToInt(SettingsManager.Current.audioOffsetMs)} ms";
    }

    private void ToggleShake()
    {
        SettingsManager.Current.reduceShakeAndFlash = !SettingsManager.Current.reduceShakeAndFlash;
        if (txtToggleShake != null) txtToggleShake.text = SettingsManager.Current.reduceShakeAndFlash ? "BẬT" : "TẮT";
    }

    private void OnDoneClicked()
    {
        SettingsManager.SaveSettings();
        if (VillageUIController.Instance != null && VillageUIController.Instance.IsMenuOpen)
            VillageUIController.Instance.CloseMenu();
        else if (customCloseTarget != null)
            customCloseTarget.SetActive(false);
        else
            gameObject.SetActive(false);
    }
}