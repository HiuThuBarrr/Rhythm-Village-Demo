using System;
using System.Collections.Generic;

[Serializable]
public class NoteData
{
    public float time;
    public int lane;
    public int type = 0;        // 0: Tap, 1: Hold, 2: Trap
    public float duration = 0f; // Thời gian đè phím (giây)
}

[Serializable]
public class OpponentEventData
{
    public float time;
    public string colorHex;
    public string dialogue;
    public int expression = -1; // -1 = tự map theo colorHex; hoặc ghi tay 0..4 trong JSON
}

[Serializable]
public class RhythmChart
{
    public string songName;
    public List<NoteData> notes = new List<NoteData>();
    public List<OpponentEventData> opponentEvents = new List<OpponentEventData>();
}