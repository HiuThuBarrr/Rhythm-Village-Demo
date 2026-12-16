using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class RhythmManager : MonoBehaviour
{
    [Header("Test Nhanh Trực Tiếp Tại RhythmScene")]
    [SerializeField] private string debugFallbackNpcId = "npc_bob";
    [SerializeField] private string debugFallbackSongId = "stage_01";
    [SerializeField] private int debugFallbackMinScore = 2500;

    [Header("Chế Độ Ghi Sheet")]
    public bool isRecordMode = false;
    public string recordOutputFileName = "new_stage.json";

    [Header("Âm Thanh & Tốc Độ Nốt")]
    public AudioSource musicSource;
    public float noteApproachTime = 1.5f;

    [Header("Ngưỡng Đánh Giá (Giây)")]
    public float perfectWindow = 0.065f;
    public float goodWindow = 0.145f;
    public float missWindow = 0.21f;

    [Header("Hệ Thống Fever")]
    [SerializeField] private Slider sliderFever;
    [SerializeField] private Image imgFeverFill;
    [SerializeField] private TextMeshProUGUI txtFeverStatus;
    [SerializeField] private float feverDuration = 8f;

    [Header("Tham Chiếu UI Giữa (4 Cột)")]
    public RhythmNote notePrefab;
    public RectTransform[] spawnPoints;
    public RectTransform hitLine;
    public TextMeshProUGUI txtJudgment;

    [Header("Tham Chiếu UI Trái (Điểm, Mục Tiêu & Combo)")]
    public TextMeshProUGUI txtScore;
    public TextMeshProUGUI txtTargetScore;
    public TextMeshProUGUI txtCombo;

    [Header("Tham Chiếu UI Phải (Avatar & Thoại Đối Thủ)")]
    public Image imgOpponentAvatar;
    public TextMeshProUGUI txtOpponentDialogue;

    [Header("Kết Nối Màn Hình Kết Quả")]
    public ResultController resultController;

    private RhythmChart currentChart;
    private List<RhythmNote> activeNotes = new List<RhythmNote>();
    private RhythmNote[] holdingNotes = new RhythmNote[4]; // Theo dõi nốt Hold đang đè trên từng làn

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

    // Biến Fever
    private float feverCharge = 0f; // 0 -> 100
    private bool isFeverActive = false;

    private void Start()
    {
        EnsureSessionContext();
        LoadSongAndChart();
        UpdateStatsUI();
        UpdateFeverUI();
        StartSong();
    }

    private void EnsureSessionContext()
    {
        if (string.IsNullOrEmpty(GameSession.SelectedSongId))
        {
            GameSession.SelectedNpcId = debugFallbackNpcId;
            GameSession.SelectedSongId = debugFallbackSongId;
            GameSession.MinScoreToPass = debugFallbackMinScore;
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
                txtOpponentDialogue.text = "[RECORD MODE] Bấm D F J K theo nhạc. Bấm S để lưu!";
        }
        else
        {
            string chartToLoad = !string.IsNullOrEmpty(GameSession.SelectedChartPath)
                ? GameSession.SelectedChartPath
                : songData?.chartPathNormal;

            TextAsset chartAsset = !string.IsNullOrEmpty(chartToLoad) ? Resources.Load<TextAsset>(chartToLoad) : null;
            if (chartAsset != null)
            {
                currentChart = JsonUtility.FromJson<RhythmChart>(chartAsset.text);
            }
            else
            {
                Debug.LogWarning("[RhythmManager] Dùng chart mẫu tích hợp sẵn (có Tap, Hold và Trap) để test.");
                currentChart = CreateFallbackDemoChart();
            }
        }

        if (songData != null && !string.IsNullOrEmpty(songData.audioPath))
        {
            AudioClip clip = Resources.Load<AudioClip>(songData.audioPath);
            if (clip != null) musicSource.clip = clip;
        }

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
            musicSource.PlayScheduled(dspStartTime);
        isPlaying = true;
    }

    private void Update()
    {
        if (!isPlaying || isFinished) return;

        float offsetSeconds = SettingsManager.Current.audioOffsetMs / 1000f;
        float songTime = (float)(AudioSettings.dspTime - dspStartTime) - offsetSeconds;

        UpdateFeverTimer(Time.deltaTime);
        HandleInput(songTime);
        UpdateOpponentEvents(songTime);

        if (!isRecordMode)
        {
            SpawnUpcomingNotes(songTime);
            UpdateHeldNotes(songTime);
            UpdateActiveNotes(songTime);
            CheckSongFinished(songTime);
        }
        else if (Keyboard.current != null && Keyboard.current.sKey.wasPressedThisFrame)
        {
            SaveRecordedChart();
        }

        // Phím tắt test nhanh: F1 = Qua màn, F2 = Rớt màn (không đủ điểm)
        if (Keyboard.current != null)
        {
            if (Keyboard.current.f1Key.wasPressedThisFrame)
            {
                score = Mathf.Max(score, GameSession.MinScoreToPass + 500);
                CompleteStage();
            }
            else if (Keyboard.current.f2Key.wasPressedThisFrame)
            {
                score = Mathf.Max(0, GameSession.MinScoreToPass - 500);
                CompleteStage();
            }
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

    private bool IsLaneKeyHeld(int lane)
    {
        if (Keyboard.current == null) return false;
        return lane switch
        {
            0 => Keyboard.current.dKey.isPressed,
            1 => Keyboard.current.fKey.isPressed,
            2 => Keyboard.current.jKey.isPressed,
            3 => Keyboard.current.kKey.isPressed,
            _ => false
        };
    }

    private void OnLanePressed(int lane, float songTime)
    {
        if (isRecordMode)
        {
            if (songTime >= 0f)
            {
                currentChart.notes.Add(new NoteData { time = Mathf.Round(songTime * 1000f) / 1000f, lane = lane, type = 0 });
                ShowJudgment($"RECORDED {lane + 1}", Color.cyan);
            }
            return;
        }

        RhythmNote closestNote = null;
        float minDiff = float.MaxValue;

        foreach (var note in activeNotes)
        {
            if (note.lane != lane || note.isBeingHeld) continue;
            float diff = Mathf.Abs(note.targetTime - songTime);
            if (diff < minDiff)
            {
                minDiff = diff;
                closestNote = note;
            }
        }

        if (closestNote == null || minDiff > missWindow) return;

        // 1. NẾU BẤM TRÚNG NỐT BẪY (TRAP) -> PHẠT NẶNG!
        if (closestNote.noteType == 2)
        {
            score = Mathf.Max(0, score - 250);
            combo = 0;
            missCount++;
            AddFeverCharge(-30f);
            if (isFeverActive) EndFever();

            UpdateStatsUI();
            ShowJudgment("TRAP! -250", new Color(1f, 0.2f, 0.2f));
            activeNotes.Remove(closestNote);
            Destroy(closestNote.gameObject);
            return;
        }

        // 2. NẾU LÀ NỐT GIỮ (HOLD) -> BẮT ĐẦU GIỮ PHÍM
        if (closestNote.noteType == 1)
        {
            if (minDiff <= goodWindow)
            {
                closestNote.isBeingHeld = true;
                holdingNotes[lane] = closestNote;

                if (minDiff <= perfectWindow)
                {
                    perfectCount++;
                    RegisterHit(150, 8f, "HOLD PERFECT!", new Color(1f, 0.85f, 0.2f));
                }
                else
                {
                    goodCount++;
                    RegisterHit(80, 4f, "HOLD GOOD", new Color(0.3f, 0.9f, 0.4f));
                }
            }
            else
            {
                RegisterMiss();
                activeNotes.Remove(closestNote);
                Destroy(closestNote.gameObject);
            }
            return;
        }

        // 3. NẾU LÀ NỐT THƯỜNG (TAP)
        if (minDiff <= perfectWindow)
        {
            perfectCount++;
            RegisterHit(300, 10f, "PERFECT!", new Color(1f, 0.85f, 0.2f));
        }
        else if (minDiff <= goodWindow)
        {
            goodCount++;
            RegisterHit(150, 5f, "GOOD", new Color(0.3f, 0.9f, 0.4f));
        }
        else
        {
            RegisterMiss();
        }

        activeNotes.Remove(closestNote);
        Destroy(closestNote.gameObject);
    }

    private void UpdateHeldNotes(float songTime)
    {
        for (int lane = 0; lane < 4; lane++)
        {
            RhythmNote held = holdingNotes[lane];
            if (held == null) continue;

            float endTime = held.targetTime + held.duration;

            // Đã giữ đủ tới cuối đuôi nốt
            if (songTime >= endTime)
            {
                RegisterHit(250, 10f, "HOLD XONG!", new Color(1f, 0.9f, 0.3f));
                activeNotes.Remove(held);
                Destroy(held.gameObject);
                holdingNotes[lane] = null;
            }
            // Người chơi nhả phím trước khi hết đuôi
            else if (!IsLaneKeyHeld(lane))
            {
                float remaining = endTime - songTime;
                if (remaining <= 0.16f)
                {
                    // Du di nếu nhả sớm dưới 0.16s ở sát cuối đuôi
                    RegisterHit(200, 8f, "HOLD GOOD!", new Color(0.3f, 0.9f, 0.4f));
                }
                else
                {
                    // Nhả quá sớm -> tính đứt chuỗi
                    RegisterMiss("NHẢ SỚM!");
                }

                activeNotes.Remove(held);
                Destroy(held.gameObject);
                holdingNotes[lane] = null;
            }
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
            newNote.Init(data.time, safeLane, data.type, data.duration, spawnPt.anchoredPosition.y, hitLine.anchoredPosition.y, noteApproachTime);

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

            if (note.isBeingHeld) continue;

            if (songTime - note.targetTime > missWindow)
            {
                if (note.noteType == 2)
                {
                    // Nốt bẫy trôi qua mà không bấm -> Né thành công, không phạt!
                    activeNotes.RemoveAt(i);
                    Destroy(note.gameObject);
                }
                else
                {
                    RegisterMiss();
                    activeNotes.RemoveAt(i);
                    Destroy(note.gameObject);
                }
            }
        }
    }

    #region Hệ Thống Fever & Tính Điểm
    private void AddFeverCharge(float amount)
    {
        if (isFeverActive) return;

        feverCharge = Mathf.Clamp(feverCharge + amount, 0f, 100f);
        if (feverCharge >= 100f)
        {
            isFeverActive = true;
            ShowJudgment("FEVER x2!", new Color(1f, 0.5f, 0.1f));
        }
        UpdateFeverUI();
    }

    private void UpdateFeverTimer(float deltaTime)
    {
        if (!isFeverActive) return;

        float drainRate = 100f / Mathf.Max(1f, feverDuration);
        feverCharge -= drainRate * deltaTime;

        if (feverCharge <= 0f)
        {
            EndFever();
        }
        UpdateFeverUI();
    }

    private void EndFever()
    {
        feverCharge = 0f;
        isFeverActive = false;
        UpdateFeverUI();
    }

    private void UpdateFeverUI()
    {
        if (sliderFever != null) sliderFever.value = feverCharge / 100f;
        if (imgFeverFill != null)
            imgFeverFill.color = isFeverActive ? new Color(1f, 0.45f, 0.1f) : new Color(0.2f, 0.8f, 1f);
        if (txtFeverStatus != null)
            txtFeverStatus.text = isFeverActive ? "FEVER x2 ĐIỂM!" : $"FEVER {Mathf.RoundToInt(feverCharge)}%";
    }

    private void RegisterHit(int basePoints, float feverGain, string label, Color color)
    {
        combo++;
        if (combo > maxCombo) maxCombo = combo;

        int multiplier = isFeverActive ? 2 : 1;
        score += (basePoints + combo * 10) * multiplier;

        AddFeverCharge(feverGain);
        UpdateStatsUI();
        ShowJudgment(isFeverActive ? $"{label} (x2)" : label, color);
    }

    private void RegisterMiss(string customLabel = "MISS")
    {
        missCount++;
        combo = 0;
        AddFeverCharge(-15f);
        UpdateStatsUI();
        ShowJudgment(customLabel, new Color(1f, 0.3f, 0.3f));
    }

    private void UpdateStatsUI()
    {
        if (txtScore != null) txtScore.text = score.ToString("D6");
        if (txtTargetScore != null) txtTargetScore.text = $"Mục tiêu: {GameSession.MinScoreToPass:N0}";
        if (txtCombo != null) txtCombo.text = combo > 0 ? $"{combo} COMBO" : "";
    }
    #endregion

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
            if (songTime >= musicSource.clip.length + 1.2f) CompleteStage();
        }
        else if (currentChart != null && nextNoteIndex >= currentChart.notes.Count && activeNotes.Count == 0 && songTime > 3f)
        {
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

        GameSession.Score = score;
        GameSession.Perfect = perfectCount;
        GameSession.Good = goodCount;
        GameSession.Miss = missCount;
        GameSession.MaxCombo = maxCombo;

        if (resultController != null)
            resultController.ShowResult();
    }

    public void SaveRecordedChart()
    {
        string dir = Path.Combine(Application.dataPath, "Resources/Data/Charts");
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, recordOutputFileName), JsonUtility.ToJson(currentChart, true));
    }

    // Chart mẫu tự sinh có đủ Tap (0), Hold (1) và Trap (2) để test ngay lập tức
    private RhythmChart CreateFallbackDemoChart()
    {
        RhythmChart demo = new RhythmChart();
        demo.opponentEvents.Add(new OpponentEventData { time = 0.5f, colorHex = "#4EA8DE", dialogue = "Cẩn thận các nốt đỏ (Trap) và giữ chặt nốt vàng (Hold)!" });

        for (int i = 0; i < 24; i++)
        {
            float t = 1.5f + i * 0.65f;
            int lane = i % 4;
            if (i % 6 == 4)
                demo.notes.Add(new NoteData { time = t, lane = lane, type = 2 }); // Nốt bẫy (Trap)
            else if (i % 5 == 2)
                demo.notes.Add(new NoteData { time = t, lane = lane, type = 1, duration = 0.8f }); // Nốt giữ (Hold)
            else
                demo.notes.Add(new NoteData { time = t, lane = lane, type = 0 }); // Nốt thường (Tap)
        }
        return demo;
    }
}