using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class RhythmManager : MonoBehaviour
{
    [Header("Test Nhanh Trực Tiếp Tại RhythmScene")]
    [Tooltip("Dùng khi bấm Play thẳng ở RhythmScene mà chưa đi qua VillageScene")]
    [SerializeField] private string debugFallbackNpcId = "npc_bob";
    [SerializeField] private string debugFallbackSongId = "stage_01";

    [Header("Chế Độ Ghi Sheet Cho Beatmapper")]
    public bool isRecordMode = false;
    public string recordOutputFileName = "new_stage.json";

    [Header("Âm Thanh & Tốc Độ Nốt")]
    public AudioSource musicSource;
    public float noteApproachTime = 1.5f;

    [Header("Ngưỡng Đánh Giá (Giây)")]
    public float perfectWindow = 0.06f;
    public float goodWindow = 0.14f;
    public float missWindow = 0.20f;

    [Header("Tham Chiếu UI Giữa (4 Cột)")]
    public RhythmNote notePrefab;
    public RectTransform[] spawnPoints;
    public RectTransform hitLine;
    public TextMeshProUGUI txtJudgment;

    [Header("Tham Chiếu UI Trái (Điểm & Combo)")]
    public TextMeshProUGUI txtScore;
    public TextMeshProUGUI txtCombo;

    [Header("Tham Chiếu UI Phải (Avatar & Thoại Đối Thủ)")]
    public Image imgOpponentAvatar;
    public TextMeshProUGUI txtOpponentDialogue;

    [Header("Kết Nối Màn Hình Kết Quả")]
    public ResultController resultController;

    private RhythmChart currentChart;
    private List<RhythmNote> activeNotes = new List<RhythmNote>();
    private int nextNoteIndex = 0;
    private int nextEventIndex = 0;

    private double dspStartTime;
    private bool isPlaying = false;
    private bool isFinished = false;

    private int score = 0;
    private int combo = 0;
    private int maxCombo = 0;
    private int perfectCount = 0;
    private int goodCount = 0;
    private int missCount = 0;

    private void Start()
    {
        EnsureSessionContext();
        LoadSongAndChart();
        StartSong();
    }

    private void EnsureSessionContext()
    {
        if (string.IsNullOrEmpty(GameSession.SelectedSongId))
        {
            GameSession.SelectedNpcId = debugFallbackNpcId;
            GameSession.SelectedSongId = debugFallbackSongId;
        }
        GameSession.ResetMatchStats();
    }

    private void LoadSongAndChart()
    {
        SongData songData = GameDatabase.GetSong(GameSession.SelectedSongId);

        if (isRecordMode)
        {
            currentChart = new RhythmChart { songName = songData != null ? songData.name : "Recorded Track" };
            if (txtOpponentDialogue != null)
                txtOpponentDialogue.text = "[RECORD MODE] Bấm D F J K theo nhạc. Bấm S để xuất file!";
        }
        else if (songData != null)
        {
            TextAsset chartAsset = Resources.Load<TextAsset>(songData.chartPath);
            if (chartAsset != null)
            {
                currentChart = JsonUtility.FromJson<RhythmChart>(chartAsset.text);
            }
            else
            {
                Debug.LogError($"[RhythmManager] Không tìm thấy file Chart tại Resources/{songData.chartPath}");
                currentChart = CreateFallbackDemoChart();
            }
        }
        else
        {
            currentChart = CreateFallbackDemoChart();
        }

        // Nạp AudioClip từ Resources nếu chưa gắn sẵn trên AudioSource
        if (songData != null && !string.IsNullOrEmpty(songData.audioPath))
        {
            AudioClip clip = Resources.Load<AudioClip>(songData.audioPath);
            if (clip != null) musicSource.clip = clip;
        }

        // Áp dụng âm lượng từ SettingsManager
        if (musicSource != null)
        {
            musicSource.loop = false;
            musicSource.volume = SettingsManager.Current.musicVolume;
        }
    }

    private void StartSong()
    {
        dspStartTime = AudioSettings.dspTime + 1.0;
        if (musicSource != null && musicSource.clip != null)
        {
            musicSource.PlayScheduled(dspStartTime);
        }
        isPlaying = true;
    }

    private void Update()
    {
        if (!isPlaying || isFinished) return;

        // Cộng/trừ độ lệch âm thanh (ms) từ bảng Cài đặt
        float offsetSeconds = SettingsManager.Current.audioOffsetMs / 1000f;
        float songTime = (float)(AudioSettings.dspTime - dspStartTime) - offsetSeconds;

        HandleInput(songTime);
        UpdateOpponentEvents(songTime);

        if (!isRecordMode)
        {
            SpawnUpcomingNotes(songTime);
            UpdateActiveNotes(songTime);
            CheckSongFinished(songTime);
        }
        else if (Keyboard.current != null && Keyboard.current.sKey.wasPressedThisFrame)
        {
            SaveRecordedChart();
        }

        // Phím F1 để tua nhanh đến màn hình kết quả khi cần test luồng nhận thưởng
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
        {
            CompleteStage();
        }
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
        if (isRecordMode)
        {
            if (songTime >= 0f)
            {
                currentChart.notes.Add(new NoteData { time = Mathf.Round(songTime * 1000f) / 1000f, lane = lane });
                ShowJudgment($"RECORDED {lane + 1}", Color.cyan);
            }
            return;
        }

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
                perfectCount++;
                RegisterHit(300, "PERFECT!", new Color(1f, 0.85f, 0.2f));
            }
            else if (minDiff <= goodWindow)
            {
                goodCount++;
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
        if (spawnPoints == null || spawnPoints.Length < 4 || currentChart?.notes == null) return;

        while (nextNoteIndex < currentChart.notes.Count &&
               currentChart.notes[nextNoteIndex].time <= songTime + noteApproachTime)
        {
            NoteData data = currentChart.notes[nextNoteIndex];
            int safeLane = Mathf.Clamp(data.lane, 0, spawnPoints.Length - 1);
            RectTransform spawnPt = spawnPoints[safeLane];

            RhythmNote newNote = Instantiate(notePrefab, spawnPt.parent);
            newNote.GetComponent<RectTransform>().anchoredPosition = spawnPt.anchoredPosition;
            newNote.Init(data.time, safeLane, spawnPt.anchoredPosition.y, hitLine.anchoredPosition.y, noteApproachTime);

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
        if (currentChart?.opponentEvents == null) return;

        while (nextEventIndex < currentChart.opponentEvents.Count &&
               currentChart.opponentEvents[nextEventIndex].time <= songTime)
        {
            OpponentEventData ev = currentChart.opponentEvents[nextEventIndex];

            if (imgOpponentAvatar != null && ColorUtility.TryParseHtmlString(ev.colorHex, out Color parsedColor))
                imgOpponentAvatar.color = parsedColor;

            if (txtOpponentDialogue != null && !string.IsNullOrEmpty(ev.dialogue))
                txtOpponentDialogue.text = ev.dialogue;

            nextEventIndex++;
        }
    }

    private void RegisterHit(int basePoints, string label, Color color)
    {
        combo++;
        if (combo > maxCombo) maxCombo = combo;
        score += basePoints + (combo * 10);
        UpdateStatsUI();
        ShowJudgment(label, color);
    }

    private void RegisterMiss()
    {
        missCount++;
        combo = 0;
        UpdateStatsUI();
        ShowJudgment("MISS", new Color(1f, 0.3f, 0.3f));
    }

    private void UpdateStatsUI()
    {
        if (txtScore != null) txtScore.text = score.ToString("D6");
        if (txtCombo != null) txtCombo.text = combo > 0 ? $"{combo} COMBO" : "";
    }

    private void ShowJudgment(string text, Color color)
    {
        if (txtJudgment == null) return;
        txtJudgment.text = text;
        txtJudgment.color = color;
    }

    private void CheckSongFinished(float songTime)
    {
        if (musicSource != null && musicSource.clip != null)
        {
            if (songTime >= musicSource.clip.length + 1.2f)
            {
                CompleteStage();
            }
        }
        else if (currentChart != null && nextNoteIndex >= currentChart.notes.Count && activeNotes.Count == 0 && songTime > 3f)
        {
            // Trường hợp test chưa có file AudioClip nhưng đã rơi hết nốt
            CompleteStage();
        }
    }

    private void CompleteStage()
    {
        if (isFinished) return;
        isFinished = true;
        isPlaying = false;

        if (musicSource != null && musicSource.isPlaying)
            musicSource.Stop();

        // Đẩy toàn bộ chỉ số trận đấu sang GameSession
        GameSession.Score = score;
        GameSession.Perfect = perfectCount;
        GameSession.Good = goodCount;
        GameSession.Miss = missCount;
        GameSession.MaxCombo = maxCombo;

        if (resultController != null)
        {
            resultController.ShowResult();
        }
    }

    public void SaveRecordedChart()
    {
        string dir = Path.Combine(Application.dataPath, "Resources/Data/Charts");
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

        string path = Path.Combine(dir, recordOutputFileName);
        File.WriteAllText(path, JsonUtility.ToJson(currentChart, true));
        if (txtOpponentDialogue != null)
            txtOpponentDialogue.text = $"Đã lưu {currentChart.notes.Count} nốt vào Resources/Data/Charts/{recordOutputFileName}!";
    }

    private RhythmChart CreateFallbackDemoChart()
    {
        RhythmChart demo = new RhythmChart();
        demo.opponentEvents.Add(new OpponentEventData { time = 0.5f, colorHex = "#4EA8DE", dialogue = "Bắt đầu nào! Giữ vững nhịp điệu nhé." });
        demo.opponentEvents.Add(new OpponentEventData { time = 5.0f, colorHex = "#FFCA3A", dialogue = "Khá lắm! Thử tăng tốc một chút xem sao!" });

        for (int i = 0; i < 16; i++)
        {
            demo.notes.Add(new NoteData { time = 1.5f + i * 0.45f, lane = i % 4 });
        }
        return demo;
    }
}