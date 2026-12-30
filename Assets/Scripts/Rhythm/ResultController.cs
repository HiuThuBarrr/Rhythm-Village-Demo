using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class ResultController : MonoBehaviour
{
    [Header("UI Thống Kê Điểm")]
    [SerializeField] private GameObject panelResult;
    [SerializeField] private TextMeshProUGUI txtResultHeader;   // VD: "QUA MÀN!" hoặc "CHƯA ĐẠT YÊU CẦU"
    [SerializeField] private TextMeshProUGUI txtSongTitle;
    [SerializeField] private TextMeshProUGUI txtScore;
    [SerializeField] private TextMeshProUGUI txtRequiredScore;  // VD: "Yêu cầu: 3,000"
    [SerializeField] private TextMeshProUGUI txtPerfect;
    [SerializeField] private TextMeshProUGUI txtGood;
    [SerializeField] private TextMeshProUGUI txtMiss;
    [SerializeField] private TextMeshProUGUI txtMaxCombo;

    [Header("UI Phần Thưởng & Mở Khóa Cốt Truyện")]
    [SerializeField] private GameObject rewardContainer;
    [SerializeField] private Image imgReward;
    [SerializeField] private TextMeshProUGUI txtRewardStatus;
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

    public bool NewReward { get; private set; }
    public void ShowResult()
    {
        if (panelResult != null) panelResult.SetActive(true);

        SongData song = GameDatabase.GetSong(GameSession.SelectedSongId);
        NPCData npc = GameDatabase.GetNPC(GameSession.SelectedNpcId);

        bool passed = GameSession.Score >= GameSession.MinScoreToPass;
        GameSession.IsStagePassed = passed;

        if (txtSongTitle != null)
        {
            string diffLabel = GameSession.IsHardMode ? "[HARD]" : "[NORMAL]";
            txtSongTitle.text = song != null ? $"{song.name} {diffLabel}" : "Kết Quả";
        }

        if (txtScore != null) txtScore.text = GameSession.Score.ToString("N0");
        if (txtRequiredScore != null) txtRequiredScore.text = $"Điểm qua màn: {GameSession.MinScoreToPass:N0}";
        if (txtPerfect != null) txtPerfect.text = GameSession.Perfect.ToString();
        if (txtGood != null) txtGood.text = GameSession.Good.ToString();
        if (txtMiss != null) txtMiss.text = GameSession.Miss.ToString();
        if (txtMaxCombo != null) txtMaxCombo.text = GameSession.MaxCombo.ToString();

        // TRƯỜNG HỢP 1: ĐẠT ĐIỂM TỐI THIỂU -> QUA MÀN & TRAO QUÀ
        if (passed)
        {
            if (txtResultHeader != null)
            {
                txtResultHeader.text = "HOÀN THÀNH GIAI ĐIỆU!";
                txtResultHeader.color = new Color(1f, 0.85f, 0.2f);
            }

            bool isFirstTimeUnlock = NewReward = SaveManager.ProcessStageVictory(GameSession.SelectedNpcId, out ItemData newItem);

            if (npc != null && !string.IsNullOrEmpty(npc.rewardItemId))
            {
                ItemData displayItem = isFirstTimeUnlock ? newItem : GameDatabase.GetItem(npc.rewardItemId);
                SFXManager.Instance?.PlayStagePass();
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

            if (txtStoryUnlock != null)
            {
                if (isFirstTimeUnlock && npc != null && !string.IsNullOrEmpty(npc.unlockStoryText))
                {
                    txtStoryUnlock.gameObject.SetActive(true);
                    txtStoryUnlock.text = npc.unlockStoryText;
                    SFXManager.Instance?.PlayRewardUnlock(); 
                }
                else
                {
                    txtStoryUnlock.gameObject.SetActive(false);
                }
            }
        }
        // TRƯỜNG HỢP 2: CHƯA ĐỦ ĐIỂM -> RỚT MÀN, KHÔNG TRAO QUÀ
        else
        {
            if (txtResultHeader != null)
            {
                txtResultHeader.text = "CHƯA ĐẠT ĐIỂM TỐI THIỂU!";
                txtResultHeader.color = new Color(1f, 0.35f, 0.35f);
                SFXManager.Instance?.PlayStageFail();
            }

            if (rewardContainer != null) rewardContainer.SetActive(false);

            if (txtStoryUnlock != null)
            {
                txtStoryUnlock.gameObject.SetActive(true);
                txtStoryUnlock.text = $"Cần đạt tối thiểu {GameSession.MinScoreToPass:N0} điểm để chinh phục thử thách này. Hãy bấm Chơi Lại!";
            }
        }
    }

    public void OnReplayClicked()
    {
        GameSession.IsReplay = true;
        GameSession.IsReturningFromBattle = false;
        GameSession.ResetMatchStats();
        SceneManager.LoadScene("RhythmScene");
    }

    public void OnReturnVillageClicked()
    {
        GameSession.IsReplay = false;
        GameSession.IsReturningFromBattle = true;
        SceneManager.LoadScene("VillageScene");
    }
}