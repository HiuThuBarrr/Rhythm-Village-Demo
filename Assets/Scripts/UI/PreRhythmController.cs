using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class PreRhythmController : MonoBehaviour
{
    [Header("UI Tham Chiếu (Theo chuẩn đặt tên Prefab)")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TextMeshProUGUI txtSongName;
    [SerializeField] private TextMeshProUGUI txtArtist;
    [SerializeField] private TextMeshProUGUI txtBpm;
    [SerializeField] private TextMeshProUGUI txtDifficulty;
    [SerializeField] private Button btnReady;
    [SerializeField] private Button btnCancel;

    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    private NPCData pendingNpc;
    private SongData pendingSong;

    private void Awake()
    {
        if (panelRoot != null) panelRoot.SetActive(false);

        if (btnReady != null) btnReady.onClick.AddListener(OnReadyClicked);
        if (btnCancel != null) btnCancel.onClick.AddListener(OnCancelClicked);
    }

    public void OpenPanel(NPCData npcData)
    {
        pendingNpc = npcData;
        pendingSong = GameDatabase.GetSong(npcData.songId);

        if (pendingSong == null)
        {
            Debug.LogError($"[PreRhythm] Không tìm thấy Song ID: {npcData.songId} trong game_database.json!");
            DialogueManager.Instance.ReturnControlToPlayer();
            return;
        }

        if (txtSongName != null) txtSongName.text = pendingSong.name;
        if (txtArtist != null) txtArtist.text = $"Nghệ sĩ: {pendingSong.artist}";
        if (txtBpm != null) txtBpm.text = $"BPM: {pendingSong.bpm}";
        if (txtDifficulty != null) txtDifficulty.text = $"Độ khó: {pendingSong.difficulty}";

        if (panelRoot != null) panelRoot.SetActive(true);
    }

    private void OnReadyClicked()
    {
        if (pendingNpc == null || pendingSong == null) return;

        // Lưu thông tin vào GameSession trước khi chuyển sang RhythmScene
        GameSession.SelectedNpcId = pendingNpc.id;
        GameSession.SelectedSongId = pendingSong.id;
        GameSession.IsReplay = false;
        GameSession.IsReturningFromBattle = false;
        GameSession.ResetMatchStats();

        SceneManager.LoadScene("RhythmScene");
    }

    private void OnCancelClicked()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
        pendingNpc = null;
        pendingSong = null;

        // Trả camera và quyền di chuyển lại cho người chơi ở làng
        DialogueManager.Instance.ReturnControlToPlayer();
    }
}