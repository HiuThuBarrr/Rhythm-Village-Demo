using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class VillageUIController : MonoBehaviour
{
    public static VillageUIController Instance { get; private set; }

    [Header("Khóa Di Chuyển Khi Mở Menu")]
    [SerializeField] private PlayerMovement25D playerMovement;

    [Header("HUD Nhiệm Vụ Góc Màn Hình (UI_HUD_Quest)")]
    [SerializeField] private TextMeshProUGUI txtHudQuestTitle;
    [SerializeField] private TextMeshProUGUI txtHudQuestDesc;

    [Header("Cụm Menu 4 Tab (UI_MainMenu_4Tabs)")]
    [SerializeField] private GameObject menuRoot;
    [SerializeField] private Button btnTabExplore;
    [SerializeField] private Button btnTabCollection;
    [SerializeField] private Button btnTabMap;
    [SerializeField] private Button btnTabSettings;

    [Header("Nội Dung Từng Tab")]
    [SerializeField] private GameObject panelCollection;
    [SerializeField] private GameObject panelMap;
    [SerializeField] private GameObject panelSettings;

    [Header("Sub-Controllers")]
    [SerializeField] private CollectionTabController collectionController;
    [SerializeField] private MapTabController mapController;
    [SerializeField] private SettingsTabController settingsController;

    public int ActiveTab { get; private set; }
    private bool drivenByRV;
    public bool IsMenuOpen => drivenByRV ? ActiveTab != 0 : menuRoot != null && menuRoot.activeSelf;

    private void Awake()
    {
        drivenByRV = GetComponent<RVInterface>() != null;
        // A legacy Canvas enabled later must not reclaim the menu or process a second ESC.
        if (!drivenByRV && Instance != null && Instance.drivenByRV) return;
        Instance = this;
        if (drivenByRV) return;
        if (menuRoot != null) menuRoot.SetActive(false);

        if (btnTabExplore != null) btnTabExplore.onClick.AddListener(CloseMenu);
        if (btnTabCollection != null) btnTabCollection.onClick.AddListener(() => SwitchTab(1));
        if (btnTabMap != null) btnTabMap.onClick.AddListener(() => SwitchTab(2));
        if (btnTabSettings != null) btnTabSettings.onClick.AddListener(() => SwitchTab(3));
    }

    private void Start()
    {
        if (!drivenByRV) RefreshQuestHUD();
    }

    private void Update()
    {
        if (Instance != this) return;
        // Không mở menu khi đang nói chuyện với NPC hoặc đang mở PreRhythmPanel
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsBusy) return;
        if (Keyboard.current == null) return;

        // Phím TAB hoặc ESC: Bật / Tắt Menu
        if (Keyboard.current.iKey.wasPressedThisFrame || Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (IsMenuOpen) CloseMenu();
            else OpenMenu(Keyboard.current.escapeKey.wasPressedThisFrame?3:1);
        }
        // Phím M: Mở nhanh Bản đồ (bấm M lần nữa để đóng)
        else if (Keyboard.current.mKey.wasPressedThisFrame)
        {
            if (IsMenuOpen && ActiveTab == 2) CloseMenu();
            else OpenMenu(2);
        }
    }

    public void RefreshQuestHUD()
    {
        QuestData currentQuest = GameDatabase.GetQuest(SaveManager.Current.currentQuestId);
        if (currentQuest != null)
        {
            if (txtHudQuestTitle != null) txtHudQuestTitle.text = currentQuest.name;
            if (txtHudQuestDesc != null) txtHudQuestDesc.text = currentQuest.description;
        }
        else
        {
            if (txtHudQuestTitle != null) txtHudQuestTitle.text = "TỰ DO KHÁM PHÁ";
            if (txtHudQuestDesc != null) txtHudQuestDesc.text = "Bạn đã hoàn thành các giai điệu chính của ngôi làng!";
        }
    }

    public void OpenMenu(int tabIndex)
    {
        if (menuRoot != null) menuRoot.SetActive(true);
        if (playerMovement != null) playerMovement.canMove = false;
        SwitchTab(tabIndex);
    }

    public void CloseMenu()
    {
        ActiveTab = 0;
        if (menuRoot != null) menuRoot.SetActive(false);
        if (playerMovement != null) playerMovement.canMove = true;
        if (!drivenByRV) RefreshQuestHUD();
    }

    public void SwitchTab(int tabIndex)
    {
        ActiveTab = tabIndex;
        if (panelCollection != null) panelCollection.SetActive(tabIndex == 1);
        if (panelMap != null) panelMap.SetActive(tabIndex == 2);
        if (panelSettings != null) panelSettings.SetActive(tabIndex == 3);

        if (RVInterface.Running) return;
        if (tabIndex == 1 && collectionController != null) collectionController.RefreshUI();
        if (tabIndex == 2 && mapController != null) mapController.RefreshUI();
        if (tabIndex == 3 && settingsController != null) settingsController.RefreshUI();
    }
}