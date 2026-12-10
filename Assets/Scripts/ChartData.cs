using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class NoteData
{
    public float time; // Thời điểm (giây) nốt chạm vạch
    public int lane;   // Cột 0, 1, 2, 3 (tương ứng D, F, J, K)
}

[Serializable]
public class OpponentEventData
{
    public float time;       // Thời điểm kích hoạt (giây)
    public string colorHex;  // Màu khối tượng trưng (VD: "#FF595E", "#FFCA3A", "#8AC926")
    public string dialogue;  // Câu thoại ngắn hiện bên cạnh avatar
}

[Serializable]
public class RhythmChart
{
    public string songName = "Demo Track";
    public float bpm = 120f;
    public List<NoteData> notes = new List<NoteData>();
    public List<OpponentEventData> opponentEvents = new List<OpponentEventData>();
}