using UnityEngine;
using TMPro;

public class MapTabController : MonoBehaviour
{
    [Header("Các Điểm Mốc Trên Bản Đồ")]
    [SerializeField] private MapLocationPin[] mapPins;

    [Header("Bảng Thông Tin Bên Phải")]
    [SerializeField] private TextMeshProUGUI txtNextObjectiveTitle;
    [SerializeField] private TextMeshProUGUI txtNextObjectiveDesc;
    [SerializeField] private TextMeshProUGUI txtChallengeProgress;
    [SerializeField] private TextMeshProUGUI txtCurrentLocation;

    public void RefreshUI()
    {
        // 1. Cập nhật trạng thái từng điểm mốc
        foreach (var pin in mapPins)
        {
            MapLocationData loc = GameDatabase.GetLocation(pin.locationId);
            if (loc == null) continue;

            if (SaveManager.Current.completedQuests.Contains(loc.requiredQuestId))
                pin.UpdatePinState(2); // Đã hoàn thành
            else if (SaveManager.Current.currentQuestId == loc.requiredQuestId)
                pin.UpdatePinState(1); // Có thể khám phá
            else
                pin.UpdatePinState(0); // Chưa mở khóa
        }

        // 2. Cập nhật Mục tiêu tiếp theo
        QuestData nextQuest = GameDatabase.GetQuest(SaveManager.Current.currentQuestId);
        if (nextQuest != null)
        {
            if (txtNextObjectiveTitle != null) txtNextObjectiveTitle.text = nextQuest.name.ToUpper();
            if (txtNextObjectiveDesc != null) txtNextObjectiveDesc.text = nextQuest.description;
        }
        else
        {
            if (txtNextObjectiveTitle != null) txtNextObjectiveTitle.text = "HOÀN THÀNH HÀNH TRÌNH";
            if (txtNextObjectiveDesc != null) txtNextObjectiveDesc.text = "Tất cả giai điệu trong làng đã được đánh thức.";
        }

        // 3. Tiến trình thử thách & Vị trí hiện tại
        int totalQuests = GameDatabase.Data?.quests != null ? GameDatabase.Data.quests.Length : 0;
        int doneQuests = SaveManager.Current.completedQuests.Count;
        if (txtChallengeProgress != null)
            txtChallengeProgress.text = $"{doneQuests} / {totalQuests} thử thách";

        MapLocationData currentLoc = GameDatabase.GetLocation(SaveManager.Current.currentLocationId);
        if (txtCurrentLocation != null)
            txtCurrentLocation.text = $"Vị trí nhân vật: {(currentLoc != null ? currentLoc.name : "Đầu làng")}";
    }
}