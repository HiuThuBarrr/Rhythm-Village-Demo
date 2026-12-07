using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.SceneManagement;

public class RhythmGameManager : MonoBehaviour
{
    [Header("Chế Độ Chơi / Ghi Sheet")]
    [Tooltip("Bật tích để vừa nghe nhạc vừa bấm D F J K tự động ghi ra file JSON")]
    public bool isRecordMode = false;
    public string chartFileName = "demo_chart.json";
    public TextAsset existingChartJson; // Kéo file JSON có sẵn vào đây khi chơi thường

    [Header("Âm Thanh & Tốc Độ Nốt")]
    public AudioSource musicSource;
    public float noteApproachTime = 1.5f; // Thời gian nốt rơi từ đỉnh xuống vạch (giây)

    [Header("Ngưỡng Đánh Giá (Giây)")]
    public float perfectWindow = 0.06f;
    public float goodWindow = 0.14f;
    public float missWindow = 0.20f;

    [Header("Tham Chiếu UI Giữa (4 Cột)")]
    public RhythmNote notePrefab;
    public RectTransform[] spawnPoints; // 4 điểm trên đỉnh (Cột 0, 1, 2, 3)
    public RectTransform hitLine;
    public TextMeshProUGUI judgmentText;

    [Header("Tham Chiếu UI Trái (Điểm & Combo)")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI comboText;

    [Header("Tham Chiếu UI Phải (Avatar & Thoại Đối Thủ)")]
    public Image opponentAvatar;
    public TextMeshProUGUI opponentDialogueText;

    private RhythmChart currentChart;
    private List<RhythmNote> activeNotes = new List<RhythmNote>();
    private int nextNoteIndex = 0;
    private int nextEventIndex = 0;

    private double dspStartTime;
    private bool isPlaying = false;
    private int score = 0;
    private int combo = 0;

    private void Start()
    {
        LoadOrCreateChart();
        StartSong();
    }

    private void LoadOrCreateChart()
    {
        if (isRecordMode)
        {
            currentChart = new RhythmChart { songName = chartFileName };
            opponentDialogueText.text = "[RECORD MODE] Bấm D F J K theo nhạc. Bấm S để lưu file!";
        }
        else if (existingChartJson != null)
        {
            currentChart = JsonUtility.FromJson<RhythmChart>(existingChartJson.text);
        }
        else
        {
            // Tạo dữ liệu mẫu nếu chưa có file JSON để test ngay
            currentChart = CreateFallbackDemoChart();
        }
    }

    private void StartSong()
    {
        dspStartTime = AudioSettings.dspTime + 1.0; // Đếm trễ 1 giây chuẩn bị
        musicSource.PlayScheduled(dspStartTime);
        isPlaying = true;
    }

    private void Update()
    {
        if (!isPlaying) return;

        float songTime = (float)(AudioSettings.dspTime - dspStartTime);

        HandleInput(songTime);
        UpdateOpponentEvents(songTime);

        if (!isRecordMode)
        {
            SpawnUpcomingNotes(songTime);
            UpdateActiveNotes(songTime);
        }
        else if (Keyboard.current != null && Keyboard.current.sKey.wasPressedThisFrame)
        {
            SaveRecordedChart();
        }
        CheckSongFinished(songTime);
    }

    // Thêm vào cuối hàm Update() của RhythmGameManager.cs
    private void CheckSongFinished(float songTime)
    {
        if (isRecordMode) return;

        // Khi nhạc đã chạy hết độ dài file AudioClip (cộng thêm 1.5s nghỉ)
        if (musicSource.clip != null && songTime >= musicSource.clip.length + 1.5f)
        {
            isPlaying = false;
            FinishStageAndReturn();
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame) FinishStageAndReturn(); //dev mode
    }

    public void FinishStageAndReturn()
    {
        GameSessionState.isReturningFromBattle = true;
        SceneManager.LoadScene(GameSessionState.villageSceneName);
    }

    private void HandleInput(float songTime)
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.dKey.wasPressedThisFrame) OnLanePressed(0, songTime);
        if (Keyboard.current.fKey.wasPressedThisFrame) OnLanePressed(1, songTime);
        if (Keyboard.current.jKey.wasPressedThisFrame) OnLanePressed(2, songTime);
        if (Keyboard.current.kKey.wasPressedThisFrame) OnLanePressed(3, songTime);
    }

    private void OnLanePressed(int lane, float songTime)
    {
        // CHẾ ĐỘ GHI SHEET: Lưu thẳng mốc thời gian và cột bấm vào danh sách
        if (isRecordMode)
        {
            if (songTime >= 0)
            {
                currentChart.notes.Add(new NoteData { time = Mathf.Round(songTime * 1000f) / 1000f, lane = lane });
                ShowJudgment($"RECORDED LANE {lane + 1}", Color.cyan);
            }
            return;
        }

        // CHẾ ĐỘ CHƠI: Tìm nốt gần nhất trong cột vừa bấm
        RhythmNote closestNote = null;
        float minDiff = float.MaxValue;

        foreach (var note in activeNotes)
        {
            if (note.lane != lane) continue;
            float diff = Mathf.Abs(note.targetTime - songTime);
            if (diff < minDiff)
            {
                minDiff = diff;
                closestNote = note;
            }
        }

        if (closestNote != null && minDiff <= missWindow)
        {
            if (minDiff <= perfectWindow)
            {
                RegisterHit(300, "PERFECT!", new Color(1f, 0.85f, 0.2f));
            }
            else if (minDiff <= goodWindow)
            {
                RegisterHit(150, "GOOD", new Color(0.3f, 0.9f, 0.4f));
            }
            else
            {
                RegisterMiss();
            }

            activeNotes.Remove(closestNote);
            Destroy(closestNote.gameObject);
        }
    }

    private void SpawnUpcomingNotes(float songTime)
    {
        while (nextNoteIndex < currentChart.notes.Count &&
               currentChart.notes[nextNoteIndex].time <= songTime + noteApproachTime)
        {
            NoteData data = currentChart.notes[nextNoteIndex];
            RectTransform spawnPt = spawnPoints[data.lane];

            RhythmNote newNote = Instantiate(notePrefab, spawnPt.parent);
            newNote.GetComponent<RectTransform>().anchoredPosition = spawnPt.anchoredPosition;
            newNote.Init(data.time, data.lane, spawnPt.anchoredPosition.y, hitLine.anchoredPosition.y, noteApproachTime);

            activeNotes.Add(newNote);
            nextNoteIndex++;
        }
    }

    private void UpdateActiveNotes(float songTime)
    {
        for (int i = activeNotes.Count - 1; i >= 0; i--)
        {
            RhythmNote note = activeNotes[i];
            note.UpdatePosition(songTime);

            // Nốt trôi qua vạch quá ngưỡng Miss -> Tính trượt
            if (songTime - note.targetTime > missWindow)
            {
                RegisterMiss();
                activeNotes.RemoveAt(i);
                Destroy(note.gameObject);
            }
        }
    }

    private void UpdateOpponentEvents(float songTime)
    {
        while (nextEventIndex < currentChart.opponentEvents.Count &&
               currentChart.opponentEvents[nextEventIndex].time <= songTime)
        {
            OpponentEventData ev = currentChart.opponentEvents[nextEventIndex];

            if (ColorUtility.TryParseHtmlString(ev.colorHex, out Color parsedColor))
            {
                opponentAvatar.color = parsedColor;
            }

            if (!string.IsNullOrEmpty(ev.dialogue))
            {
                opponentDialogueText.text = ev.dialogue;
            }

            nextEventIndex++;
        }
    }

    private void RegisterHit(int points, string label, Color color)
    {
        combo++;
        score += points + (combo * 10);
        UpdateStatsUI();
        ShowJudgment(label, color);
    }

    private void RegisterMiss()
    {
        combo = 0;
        UpdateStatsUI();
        ShowJudgment("MISS", new Color(1f, 0.3f, 0.3f));
    }

    private void UpdateStatsUI()
    {
        scoreText.text = score.ToString("D6");
        comboText.text = combo > 0 ? $"{combo} COMBO" : "";
    }

    private void ShowJudgment(string text, Color color)
    {
        judgmentText.text = text;
        judgmentText.color = color;
    }

    // Xuất file JSON thẳng vào thư mục Assets để dùng ngay hoặc chỉnh bằng tool ngoài
    public void SaveRecordedChart()
    {
        string path = Path.Combine(Application.dataPath, chartFileName);
        string json = JsonUtility.ToJson(currentChart, true);
        File.WriteAllText(path, json);
        opponentDialogueText.text = $"Đã lưu {currentChart.notes.Count} nốt vào Assets/{chartFileName}!";
        Debug.Log($"Saved Chart to: {path}");
    }

    private RhythmChart CreateFallbackDemoChart()
    {
        RhythmChart demo = new RhythmChart();
        demo.opponentEvents.Add(new OpponentEventData { time = 0.5f, colorHex = "#4EA8DE", dialogue = "Bắt đầu nào! Giữ vững nhịp điệu nhé." });
        demo.opponentEvents.Add(new OpponentEventData { time = 6.0f, colorHex = "#FFCA3A", dialogue = "Khá lắm! Thử tăng tốc một chút xem sao!" });
        demo.opponentEvents.Add(new OpponentEventData { time = 12.0f, colorHex = "#FF595E", dialogue = "Cảm xúc đang dâng trào rồi đấy!!" });

        for (int i = 0; i < 30; i++)
        {
            demo.notes.Add(new NoteData { time = 2.0f + i * 0.5f, lane = i % 4 });
        }
        return demo;
    }
}