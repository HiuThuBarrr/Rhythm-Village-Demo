using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public static class GameDatabase
{
    private static GameDatabaseData _data;
    public static GameDatabaseData Data
    {
        get
        {
            if (_data == null) LoadDatabase();
            return _data;
        }
    }

    public static void LoadDatabase()
    {
        TextAsset json = Resources.Load<TextAsset>("Data/game_database");
        if (json == null)
        {
            Debug.LogError("[GameDatabase] Không tìm thấy file Resources/Data/game_database.json!");
            _data = new GameDatabaseData();
            return;
        }

        _data = JsonUtility.FromJson<GameDatabaseData>(json.text);
        ValidateDatabase();
        Debug.Log("[GameDatabase] Tải dữ liệu thành công!");
    }

    private static void ValidateDatabase()
    {
        if (_data?.npcs == null) return;
        HashSet<string> ids = new HashSet<string>();
        foreach (var npc in _data.npcs)
        {
            if (!ids.Add(npc.id))
                Debug.LogWarning($"[GameDatabase] Cảnh báo trùng NPC ID: {npc.id}");
        }
    }

    public static NPCData GetNPC(string id) => Data?.npcs?.FirstOrDefault(x => x.id == id);
    public static SongData GetSong(string id) => Data?.songs?.FirstOrDefault(x => x.id == id);
    public static ItemData GetItem(string id) => Data?.items?.FirstOrDefault(x => x.id == id);
    public static QuestData GetQuest(string id) => Data?.quests?.FirstOrDefault(x => x.id == id);
    public static MapLocationData GetLocation(string id) => Data?.mapLocations?.FirstOrDefault(x => x.id == id);
}