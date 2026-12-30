using System.IO;
using UnityEngine;

public static class SaveManager
{
    private static PlayerSaveData _currentSave;
    public static PlayerSaveData Current
    {
        get
        {
            if (_currentSave == null) LoadGame();
            return _currentSave;
        }
    }

    private static string FilePath => Path.Combine(Application.persistentDataPath, "save_data.json");

    public static void LoadGame()
    {
        if (File.Exists(FilePath))
        {
            string json = File.ReadAllText(FilePath);
            _currentSave = JsonUtility.FromJson<PlayerSaveData>(json);
        }
        else
        {
            _currentSave = new PlayerSaveData();
        }
    }

    public static void SaveGame()
    {
        Current.hasSave = true;
        string json = JsonUtility.ToJson(Current, true);
        File.WriteAllText(FilePath, json);
    }

    public static void ResetSave()
    {
        _currentSave = new PlayerSaveData { hasSave = true };
        if (GameDatabase.Data?.quests != null && GameDatabase.Data.quests.Length > 0)
        {
            _currentSave.currentQuestId = GameDatabase.Data.quests[0].id;
            _currentSave.currentLocationId = GameDatabase.Data.quests[0].mapLocationId;
        }
        SaveGame();
    }

    // Xử lý hoàn thành màn chơi & nhận thưởng (trả về true nếu là lần đầu mở khóa món đồ)
    public static bool ProcessStageVictory(string npcId, out ItemData newlyUnlockedItem)
    {
        newlyUnlockedItem = null;
        NPCData npc = GameDatabase.GetNPC(npcId);
        if (npc == null || !RVOrder.Allowed(npcId)) return false;

        if (!Current.completedNpcs.Contains(npcId))
            Current.completedNpcs.Add(npcId);

        if (!string.IsNullOrEmpty(npc.songId) && !Current.completedSongs.Contains(npc.songId))
            Current.completedSongs.Add(npc.songId);

        // Chống nhận thưởng 2 lần khi bấm Replay
        bool isFirstTimeReward = false;
        if (!string.IsNullOrEmpty(npc.rewardItemId) && !Current.unlockedItems.Contains(npc.rewardItemId))
        {
            Current.unlockedItems.Add(npc.rewardItemId);
            Current.newlyUnlockedItems.Add(npc.rewardItemId);
            newlyUnlockedItem = GameDatabase.GetItem(npc.rewardItemId);
            isFirstTimeReward = true;
        }

        // Cập nhật nhiệm vụ tiếp theo (nếu là nhiệm vụ cuối -> đưa currentQuestId về rỗng)
        if (!string.IsNullOrEmpty(npc.linkedQuestId) && !Current.completedQuests.Contains(npc.linkedQuestId))
        {
            Current.completedQuests.Add(npc.linkedQuestId);
            QuestData currentQuest = GameDatabase.GetQuest(npc.linkedQuestId);
            if (currentQuest != null)
            {
                if (!string.IsNullOrEmpty(currentQuest.nextQuestId))
                {
                    Current.currentQuestId = currentQuest.nextQuestId;
                    QuestData nextQuest = GameDatabase.GetQuest(currentQuest.nextQuestId);
                    if (nextQuest != null)
                        Current.currentLocationId = nextQuest.mapLocationId;
                }
                else
                {
                    Current.currentQuestId = ""; // Không còn nhiệm vụ tiếp theo về khám phá
                }
            }
        }

        RVOrder.Align();
        SaveGame();
        return isFirstTimeReward;
    }
}