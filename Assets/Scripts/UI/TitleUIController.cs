using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class TitleUIController : MonoBehaviour
{
    [Header("Nút Bấm Chính")]
    [SerializeField] private Button btnNewGame;
    [SerializeField] private Button btnContinue;
    [SerializeField] private Button btnSettings;
    [SerializeField] private Button btnQuit;

    [Header("Bảng Cài Đặt (Dùng chung Prefab Settings)")]
    [SerializeField] private GameObject panelSettings;
    [SerializeField] private SettingsTabController settingsController;

    private void Start()
    {
        if (panelSettings != null) panelSettings.SetActive(false);

        // Chỉ cho phép bấm Tiếp tục nếu đã có file save_data.json
        if (btnContinue != null)
            btnContinue.interactable = SaveManager.Current.hasSave;

        if (btnNewGame != null) btnNewGame.onClick.AddListener(OnNewGameClicked);
        if (btnContinue != null) btnContinue.onClick.AddListener(OnContinueClicked);
        if (btnSettings != null) btnSettings.onClick.AddListener(OnSettingsClicked);
        if (btnQuit != null) btnQuit.onClick.AddListener(OnQuitClicked);
    }

    private void OnNewGameClicked()
    {
        SaveManager.ResetSave();
        GameSession.IsReturningFromBattle = false;
        SceneManager.LoadScene("VillageScene");
    }

    private void OnContinueClicked()
    {
        SaveManager.LoadGame();
        GameSession.IsReturningFromBattle = false;
        SceneManager.LoadScene("VillageScene");
    }

    private void OnSettingsClicked()
    {
        if (panelSettings != null)
        {
            panelSettings.SetActive(true);
            if (settingsController != null) settingsController.RefreshUI();
        }
    }

    private void OnQuitClicked()
    {
        Application.Quit();
    }
}