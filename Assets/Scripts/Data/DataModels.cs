using System;
using System.Collections.Generic;

[Serializable]
public class GameDatabaseData
{
    public ItemData[] items;
    public QuestData[] quests;
    public MapLocationData[] mapLocations;
    public NPCData[] npcs;
    public SongData[] songs;
}

[Serializable]
public class ItemData
{
    public string id;
    public string name;
    public string category;
    public string description;
    public string sourceText;
    public string icon;
}

[Serializable]
public class QuestData
{
    public string id;
    public string name;
    public string description;
    public string targetNpcId;
    public string mapLocationId;
    public string nextQuestId;
}

[Serializable]
public class MapLocationData
{
    public string id;
    public string name;
    public string requiredQuestId;
}

[Serializable]
public class RhythmDialogue
{
    public string[] sections;
    public string perfect;
    public string fever;
    public string miss;
    public string trap;
}

[Serializable]
public class NPCData
{
    public string id;
    public string name;
    public string avatar; // Tên file ảnh trong Resources/Icons/ (VD: "avt_bob")
    public string songId;
    public string linkedQuestId;
    public string dialogueLocked;
    public RhythmDialogue rhythmDialogue;
    public string[] dialogueBefore;
    public string[] dialogueAfter;
    public string rewardItemId;
    public string unlockStoryText;
}

[Serializable]
public class SongData
{
    public string id;
    public string name;
    public string artist;
    public int bpm;
    public string audioPath;
    public string chartPathNormal;
    public int minScoreNormal = 3000;
    public string chartPathHard;
    public int minScoreHard = 6000;
}

[Serializable]
public class PlayerSaveData
{
    public bool hasSave = false;
    public string currentQuestId = "quest_001";
    public string currentLocationId = "loc_gate";
    public string equippedAccessoryId = "";

    public List<string> unlockedItems = new List<string>();
    public List<string> newlyUnlockedItems = new List<string>();
    public List<string> completedQuests = new List<string>();
    public List<string> completedNpcs = new List<string>();
    public List<string> completedSongs = new List<string>();
}

[Serializable]
public class SettingsData
{
    public float masterVolume = 0.8f;
    public float musicVolume = 0.8f;
    public float sfxVolume = 0.6f;
    public float keyVolume = 0.6f;
    public float audioOffsetMs = 0f;
    public bool reduceShakeAndFlash = false;
}