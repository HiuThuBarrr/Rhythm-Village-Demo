using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class ResultController : MonoBehaviour
{
    [Header("UI Tham Chiếu (Theo chuẩn đặt tên Prefab)")]
    [SerializeField] private GameObject panelResult;
    [SerializeField] private TextMeshProUGUI txtSongTitle;
    [SerializeField] private TextMeshProUGUI txtScore;
    [SerializeField] private TextMeshProUGUI txtPerfect;
    [SerializeField] private TextMeshProUGUI txtGood;
    [SerializeField] private TextMeshProUGUI txtMiss;
    [SerializeField] private TextMeshProUGUI txtMaxCombo;

    [Header("UI Phần Thưởng & Mở Khóa Cốt Truyện")]
    [SerializeField] private GameObject rewardContainer;
    [SerializeField] private Image imgReward;
    [SerializeField] private TextMeshProUGUI txtRewardStatus; // VD: "MỚI MỞ KHÓA!" hoặc "ĐÃ SỞ HỮU"
    [SerializeField] private TextMeshProUGUI txtRewardName;
    [SerializeField] private TextMeshProUGUI txtStoryUnlock;

    [Header("Nút Điều Hướng")]
    [SerializeField] private Button btnReplay;
    [SerializeField] private Button btnReturnVillage;

    private void Awake()
    {
        if (panelResult != null) panelResult.SetActive(false);

        if (btnReplay != null) btnReplay.onClick.AddListener(OnReplayClicked);
        if (btnReturnVillage != null) btnReturnVillage.onClick.AddListener(OnReturnVillageClicked);
    }

    public void ShowResult()
    {
        if (panelResult != null) panelResult.SetActive(true);

        SongData song = GameDatabase.GetSong(GameSession.SelectedSongId);
        NPCData npc = GameDatabase.GetNPC(GameSession.SelectedNpcId);

        if (txtSongTitle != null)
            txtSongTitle.text = song != null ? song.name : "Hoàn Thành Giai Điệu";

        // 1. Đổ thống kê điểm số từ GameSession
        if (txtScore != null) txtScore.text = GameSession.Score.ToString("D6");
        if (txtPerfect != null) txtPerfect.text = GameSession.Perfect.ToString();
        if (txtGood != null) txtGood.text = GameSession.Good.ToString();
        if (txtMiss != null) txtMiss.text = GameSession.Miss.ToString();
        if (txtMaxCombo != null) txtMaxCombo.text = GameSession.MaxCombo.ToString();

        // 2. Xử lý mở khóa kỷ vật & lưu tiến trình (SaveManager tự chống nhận trùng khi Replay)
        bool isFirstTimeUnlock = SaveManager.ProcessStageVictory(GameSession.SelectedNpcId, out ItemData newItem);

        if (npc != null && !string.IsNullOrEmpty(npc.rewardItemId))
        {
            ItemData displayItem = isFirstTimeUnlock ? newItem : GameDatabase.GetItem(npc.rewardItemId);

            if (displayItem != null && rewardContainer != null)
            {
                rewardContainer.SetActive(true);
                if (txtRewardName != null) txtRewardName.text = displayItem.name;
                if (txtRewardStatus != null)
                    txtRewardStatus.text = isFirstTimeUnlock ? "MỞ KHÓA KỶ VẬT MỚI!" : "KỶ VẬT ĐÃ SỞ HỮU";

                if (imgReward != null && !string.IsNullOrEmpty(displayItem.icon))
                {
                    Sprite iconSprite = Resources.Load<Sprite>($"Icons/{displayItem.icon}");
                    if (iconSprite != null) imgReward.sprite = iconSprite;
                }
            }
        }
        else if (rewardContainer != null)
        {
            rewardContainer.SetActive(false);
        }

        // 3. Hiển thị thông báo mở khóa cốt truyện tiếp theo (chỉ hiện rõ ở lần đầu hoàn thành)
        if (txtStoryUnlock != null)
        {
            if (isFirstTimeUnlock && npc != null && !string.IsNullOrEmpty(npc.unlockStoryText))
            {
                txtStoryUnlock.gameObject.SetActive(true);
                txtStoryUnlock.text = npc.unlockStoryText;
            }
            else
            {
                txtStoryUnlock.gameObject.SetActive(false);
            }
        }
    }

    private void OnReplayClicked()
    {
        GameSession.IsReplay = true;
        GameSession.IsReturningFromBattle = false;
        GameSession.ResetMatchStats();

        SceneManager.LoadScene("RhythmScene");
    }

    private void OnReturnVillageClicked()
    {
        GameSession.IsReplay = false;
        GameSession.IsReturningFromBattle = true;

        SceneManager.LoadScene("VillageScene");
    }
}