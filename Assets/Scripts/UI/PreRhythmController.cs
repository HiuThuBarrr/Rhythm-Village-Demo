using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class PreRhythmController : MonoBehaviour
{
    [Header("UI Thông Tin Bài Hát")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TextMeshProUGUI txtSongName;
    [SerializeField] private TextMeshProUGUI txtArtist;
    [SerializeField] private TextMeshProUGUI txtBpm;
    [SerializeField] private TextMeshProUGUI txtMinScore;
    [SerializeField] private TextMeshProUGUI txtDifficultyNote;

    [Header("Nút Chọn Độ Khó")]
    [SerializeField] private Button btnNormal;
    [SerializeField] private Button btnHard;
    [SerializeField] private Color selectedBtnColor = new Color(1f, 0.82f, 0.25f);
    [SerializeField] private Color normalBtnColor = Color.white;

    [Header("Nút Điều Hướng")]
    [SerializeField] private Button btnReady;
    [SerializeField] private Button btnCancel;

    // RV draws its own Ready screen even when the old panel has an inactive parent.
    public bool IsOpen => RVInterface.Running ? isOpenRequested : panelRoot != null && panelRoot.activeInHierarchy;

    public NPCData Opponent => pendingNpc;
    public SongData Track => pendingSong;
    public bool Hard => isHardSelected;
    private NPCData pendingNpc;
    private SongData pendingSong;
    private bool isHardSelected = false;
    private bool hasInitialized = false;
    private bool isOpenRequested = false;

    private void Awake()
    {
        InitListeners();
        // Nếu Awake lần đầu bị đánh thức bởi chính lệnh OpenPanel() thì không tự tắt lại
        if (!isOpenRequested && panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void InitListeners()
    {
        if (hasInitialized) return;
        hasInitialized = true;

        if (btnNormal != null) btnNormal.onClick.AddListener(() => SelectDifficulty(false));
        if (btnHard != null) btnHard.onClick.AddListener(() => SelectDifficulty(true));
        if (btnReady != null) btnReady.onClick.AddListener(OnReadyClicked);
        if (btnCancel != null) btnCancel.onClick.AddListener(OnCancelClicked);
    }

    public void OpenPanel(NPCData npcData)
    {
        if(npcData==null||!RVOrder.Allowed(npcData.id)){OnCancelClicked();return;}
        pendingNpc = npcData;
        pendingSong = GameDatabase.GetSong(npcData.songId);

        if (pendingSong == null)
        {
            Debug.LogError($"[PreRhythm] Không tìm thấy Song ID: {npcData.songId}");
            isOpenRequested = false;
            DialogueManager.Instance.ReturnControlToPlayer();
            return;
        }

        if (txtSongName != null) txtSongName.text = pendingSong.name;
        if (txtArtist != null) txtArtist.text = $"Nghệ sĩ: {pendingSong.artist}";
        if (txtBpm != null) txtBpm.text = $"BPM: {pendingSong.bpm}";

        SelectDifficulty(false);

        isOpenRequested = true;
        InitListeners();
        if (panelRoot != null) panelRoot.SetActive(true);
    }

    public void SelectDifficulty(bool hard)
    {
        isHardSelected = hard;
        if (pendingSong == null) return;

        int targetScore = hard ? pendingSong.minScoreHard : pendingSong.minScoreNormal;

        if (txtMinScore != null)
            txtMinScore.text = $"Điểm tối thiểu qua màn: {targetScore:N0}";

        if (txtDifficultyNote != null)
            txtDifficultyNote.text = hard
                ? "HARD: Tốc độ cao, nhiều nốt giữ (Hold) và nốt bẫy (Trap)!"
                : "NORMAL: Nhịp điệu tiêu chuẩn, ít bẫy.";

        if (btnNormal != null) btnNormal.image.color = !hard ? selectedBtnColor : normalBtnColor;
        if (btnHard != null) btnHard.image.color = hard ? selectedBtnColor : normalBtnColor;
    }

    public void OnReadyClicked()
    {
        if (pendingNpc == null || pendingSong == null || !RVOrder.Allowed(pendingNpc.id)) return;

        string chosenChart = isHardSelected && !string.IsNullOrEmpty(pendingSong.chartPathHard)
            ? pendingSong.chartPathHard
            : pendingSong.chartPathNormal;

        GameSession.SelectedNpcId = pendingNpc.id;
        GameSession.SelectedSongId = pendingSong.id;
        GameSession.IsHardMode = isHardSelected;
        GameSession.SelectedChartPath = chosenChart;
        GameSession.MinScoreToPass = isHardSelected ? pendingSong.minScoreHard : pendingSong.minScoreNormal;

        GameSession.IsReplay = false;
        GameSession.IsReturningFromBattle = false;
        GameSession.ResetMatchStats();

        SceneManager.LoadScene("RhythmScene");
    }

    public void OnCancelClicked()
    {
        isOpenRequested = false;
        if (panelRoot != null) panelRoot.SetActive(false);
        pendingNpc = null;
        pendingSong = null;
        DialogueManager.Instance.ReturnControlToPlayer();
    }
}