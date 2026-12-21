using System.Collections.Generic;
using System.Xml.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RhythmManager : MonoBehaviour
{
    [Header("Test Nhanh Trực Tiếp Tại RhythmScene")]
    [SerializeField] private string debugFallbackNpcId = "npc_bob";
    [SerializeField] private string debugFallbackSongId = "stage_01";
    [SerializeField] private int debugFallbackMinScore = 2500;

    [Header("Âm Thanh & Tốc Độ Nốt")]
    public AudioSource musicSource;
    public float noteApproachTime = 1.5f;

    [Header("Ngưỡng Đánh Giá (Giây)")]
    public float perfectWindow = 0.065f;
    public float goodWindow = 0.145f;
    public float missWindow = 0.21f;

    [Header("Menu Tạm Dừng (Pause - Phím ESC)")]
    [SerializeField] private GameObject panelPause;
    [SerializeField] private Button btnResume;
    [SerializeField] private Button btnPauseRestart;
    [SerializeField] private Button btnPauseExitVillage;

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
    // Sprite Editor order, left to right. The same five poses are used by all six NPCs.
    private enum Pose { Neutral = 0, Laugh = 1, Smirk = 2, Surprised = 3, Gentle = 4 }
    private Sprite[] opponentSprites = new Sprite[0];
    private RhythmDialogue dialogue;
    private string sectionLine = "";
    private int perfectStreak, missStreak;
    private float reactionUntil;
    private bool reacting;

    [Header("Kết Nối Màn Hình Kết Quả")]
    public ResultController resultController;

    private RhythmChart currentChart;
    private List<RhythmNote> activeNotes = new List<RhythmNote>();
    private RhythmNote[] holdingNotes = new RhythmNote[4];

    private int nextNoteIndex = 0;
    private int nextEventIndex = 0;

    private double dspStartTime;
    private double pausedAtDsp;
    private bool pausedDuringLeadIn = false;
    private bool isPaused = false;
    private bool isPlaying = false;
    private bool isFinished = false;

    public bool Paused => isPaused;
    public bool Finished => isFinished;
    public int Points => score;
    public int Chain => combo;
    public float Charge => feverCharge;
    public bool Fever => isFeverActive;
    public float Elapsed => Mathf.Max(0,(float)((isPaused ? pausedAtDsp : AudioSettings.dspTime)-dspStartTime));
    public float JudgeAt {get;private set;} = -5;
    public string Verdict {get;private set;} = "";
    private int score = 0;
    private int combo = 0;
    private int maxCombo = 0;
    private int perfectCount = 0;
    private int goodCount = 0;
    private int missCount = 0;

    private float feverCharge = 0f;
    private bool isFeverActive = false;

    private void Awake()
    {
        if (panelPause != null) panelPause.SetActive(false);

        if (btnResume != null) btnResume.onClick.AddListener(ResumeGame);
        if (btnPauseRestart != null) btnPauseRestart.onClick.AddListener(OnPauseRestartClicked);
        if (btnPauseExitVillage != null) btnPauseExitVillage.onClick.AddListener(OnPauseExitVillageClicked);
    }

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
        NPCData npcData = GameDatabase.GetNPC(GameSession.SelectedNpcId);
        string chartToLoad = GameSession.SelectedChartPath;
        if (songData != null && (string.IsNullOrEmpty(chartToLoad) ||
            (chartToLoad != songData.chartPathNormal && chartToLoad != songData.chartPathHard)))
        {
            chartToLoad = GameSession.IsHardMode && !string.IsNullOrEmpty(songData.chartPathHard)
                ? songData.chartPathHard : songData.chartPathNormal;
        }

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

        if (songData != null && !string.IsNullOrEmpty(songData.audioPath))
        {
            AudioClip clip = Resources.Load<AudioClip>(songData.audioPath);
            if (clip != null)
            {
                musicSource.clip = clip;
                if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            }
        }

        if (musicSource != null)
        {
            musicSource.loop = false;
            musicSource.volume = SettingsManager.Current.musicVolume;
        }
        // 3. Nạp dải 5 biểu cảm của NPC (sắp xếp trái -> phải theo rect.x)
        dialogue = npcData?.rhythmDialogue;
        if (txtOpponentDialogue != null) txtOpponentDialogue.text = "";
        opponentSprites = npcData != null ? LoadSortedAvatarSprites(npcData.avatar) : new Sprite[0];
        if (imgOpponentAvatar != null)
        {
            if (opponentSprites.Length > 0)
            {
                imgOpponentAvatar.enabled = true;
                imgOpponentAvatar.preserveAspect = true;
                SetOpponentExpression(0);
            }
            else
            {
                imgOpponentAvatar.enabled = false;
            }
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

        // Bắt phím ESC bật / tắt menu Pause
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isPaused) ResumeGame();
            else PauseGame();
            return;
        }

        if (isPaused) return;

        float offsetSeconds = SettingsManager.Current.audioOffsetMs / 1000f;
        float songTime = (float)(AudioSettings.dspTime - dspStartTime) - offsetSeconds;

        UpdateFeverTimer(Time.deltaTime);
        SpawnUpcomingNotes(songTime);
        HandleInput(songTime);
        UpdateHeldNotes(songTime);
        UpdateActiveNotes(songTime);
        UpdateOpponentEvents(songTime);
        CheckSongFinished(songTime);

#if UNITY_EDITOR
        // Phím tắt test nhanh chỉ hoạt động trong Unity Editor (tự biến mất khi build .exe)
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
#endif
    }

    #region Hệ Thống Pause / Resume Chuẩn dspTime
    public void PauseGame()
    {
        if (isPaused || isFinished) return;

        edges.Clear();
        isPaused = true;
        pausedAtDsp = AudioSettings.dspTime;
        pausedDuringLeadIn = pausedAtDsp < dspStartTime;

        if (musicSource != null)
        {
            if (pausedDuringLeadIn)
                musicSource.Stop();
            else
                musicSource.Pause();
        }

        if (panelPause != null) panelPause.SetActive(true);
        SFXManager.Instance?.PlayClick();
    }

    public void ResumeGame()
    {
        if (!isPaused) return;

        double pauseDuration = AudioSettings.dspTime - pausedAtDsp;
        dspStartTime += pauseDuration;

        if (musicSource != null && musicSource.clip != null)
        {
            if (pausedDuringLeadIn)
                musicSource.PlayScheduled(dspStartTime);
            else
                musicSource.UnPause();
        }

        for(int i=0;i<4;i++)laneHeld[i]=laneActions[i].IsPressed();
        isPaused = false;
        if (panelPause != null) panelPause.SetActive(false);
        SFXManager.Instance?.PlayClick();
    }

    public void OnPauseRestartClicked()
    {
        SFXManager.Instance?.PlayClick();
        if (musicSource != null) musicSource.Stop();
        GameSession.IsReplay = true;
        GameSession.IsReturningFromBattle = false;
        GameSession.ResetMatchStats();
        SceneManager.LoadScene("RhythmScene");
    }

    public void OnPauseExitVillageClicked()
    {
        SFXManager.Instance?.PlayClick();
        if (musicSource != null) musicSource.Stop();
        GameSession.IsReplay = false;
        GameSession.IsReturningFromBattle = false;
        GameSession.IsStagePassed = false;
        SceneManager.LoadScene("VillageScene");
    }
    #endregion

    // Input System timestamps are in the realtime clock domain. Convert once per
    // update to song time so a long frame does not shift a press or a hold release.
    readonly InputAction[] laneActions = new InputAction[4];
    readonly Queue<(int lane, bool down, double time)> edges = new(16);
    readonly bool[] laneHeld = new bool[4];
    void OnEnable()
    {
        for (int i=0; i<4; i++)
        {
            int lane=i;
            var key = new InputAction("Lane"+i, InputActionType.Button, "<Keyboard>/"+ "dfjk"[i]);
            laneActions[i]=key;
            key.performed += ctx => Capture(lane, true, ctx.time);
            key.canceled += ctx => Capture(lane, false, ctx.time);
            key.Enable();
        }
    }
    void OnDisable()
    {
        foreach (var action in laneActions) action?.Dispose();
        edges.Clear();
        System.Array.Clear(laneHeld,0,4);
    }
    void Capture(int lane,bool down,double time)
    {
        if (isPlaying && !isPaused && !isFinished) edges.Enqueue((lane,down,time));
    }
    private void HandleInput(float songTime)
    {
        double now = Time.realtimeSinceStartupAsDouble;
        while (edges.Count>0)
        {
            var edge=edges.Dequeue();
            float at=songTime-Mathf.Max(0,(float)(now-edge.time));
            laneHeld[edge.lane]=edge.down;
            UpdateHeldNotes(at);
            if (edge.down && !holdingNotes[edge.lane]) OnLanePressed(edge.lane,at);
        }
    }
    private bool IsLaneKeyHeld(int lane) => laneHeld[lane];

    private void OnLanePressed(int lane, float songTime)
    {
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
        if(closestNote.noteType!=2 && minDiff<=goodWindow)RVInterface.Burst(lane,minDiff<=perfectWindow);

        // 1. Nốt bẫy (Trap)
        if (closestNote.noteType == 2)
        {
            score = Mathf.Max(0, score - 250);
            combo = 0;
            missCount++;
            AddFeverCharge(-30f);
            if (isFeverActive) EndFever();
            RecordMistake(true);

            SFXManager.Instance?.PlayTrap();
            UpdateStatsUI();
            ShowJudgment("TRAP! -250", new Color(1f, 0.2f, 0.2f));
            activeNotes.Remove(closestNote);
            Destroy(closestNote.gameObject);
            return;
        }

        // 2. Nốt giữ (Hold)
        if (closestNote.noteType == 1)
        {
            if (minDiff <= goodWindow)
            {
                closestNote.isBeingHeld = true;
                holdingNotes[lane] = closestNote;

                if (minDiff <= perfectWindow)
                {
                    perfectCount++;
                    SFXManager.Instance?.PlayPerfect();
                    RegisterHit(150, 8f, "HOLD PERFECT!", new Color(1f, 0.85f, 0.2f), perfectHead: true);
                }
                else
                {
                    goodCount++;
                    SFXManager.Instance?.PlayGood();
                    RegisterHit(80, 4f, "HOLD GOOD", new Color(0.3f, 0.9f, 0.4f), perfectHead: false);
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

        // 3. Nốt thường (Tap)
        if (minDiff <= perfectWindow)
        {
            perfectCount++;
            SFXManager.Instance?.PlayPerfect();
            RegisterHit(300, 10f, "PERFECT!", new Color(1f, 0.85f, 0.2f), perfectHead: true);
        }
        else if (minDiff <= goodWindow)
        {
            goodCount++;
            SFXManager.Instance?.PlayGood();
            RegisterHit(150, 5f, "GOOD", new Color(0.3f, 0.9f, 0.4f), perfectHead: false);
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

            if (songTime >= endTime)
            {
                RVInterface.Burst(lane,true);
                SFXManager.Instance?.PlayPerfect();
                RegisterHit(250, 10f, "HOLD XONG!", new Color(1f, 0.9f, 0.3f));
                activeNotes.Remove(held);
                Destroy(held.gameObject);
                holdingNotes[lane] = null;
            }
            else if (!IsLaneKeyHeld(lane))
            {
                float remaining = endTime - songTime;
                if (remaining <= 0.16f)
                {
                    SFXManager.Instance?.PlayGood();
                    RegisterHit(200, 8f, "HOLD GOOD!", new Color(0.3f, 0.9f, 0.4f));
                }
                else
                {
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
                if (note.noteType != 2)
                    RegisterMiss();

                activeNotes.RemoveAt(i);
                Destroy(note.gameObject);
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
            SFXManager.Instance?.PlayFever();
            ShowJudgment("FEVER x2!", new Color(1f, 0.5f, 0.1f));
        }
        UpdateFeverUI();
    }

    private void UpdateFeverTimer(float deltaTime)
    {
        if (!isFeverActive) return;

        float drainRate = 100f / Mathf.Max(1f, feverDuration);
        feverCharge -= drainRate * deltaTime;

        if (feverCharge <= 0f) EndFever();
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

    private void RegisterHit(int basePoints, float feverGain, string label, Color color, bool? perfectHead = null)
    {
        combo++;
        if (combo > maxCombo) maxCombo = combo;

        int multiplier = isFeverActive ? 2 : 1;
        score += (basePoints + combo * 10) * multiplier;

        bool wasFever = isFeverActive;
        AddFeverCharge(feverGain);
        missStreak = 0;
        // Count heads only. A successful hold release is not a second Perfect.
        if (perfectHead.HasValue) perfectStreak = perfectHead.Value ? perfectStreak + 1 : 0;
        if (!wasFever && isFeverActive)
            React(Pose.Surprised, dialogue?.fever);
        else if (!isFeverActive && perfectHead == true && perfectStreak == 5)
            React(Pose.Laugh, dialogue?.perfect);
        UpdateStatsUI();
        ShowJudgment(isFeverActive ? $"{label} (x2)" : label, color);
    }

    private void RegisterMiss(string customLabel = "MISS")
    {
        missCount++;
        combo = 0;
        AddFeverCharge(-15f);
        RecordMistake(false);
        SFXManager.Instance?.PlayMiss();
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

    private void RecordMistake(bool trap)
    {
        perfectStreak = 0;
        missStreak++;
        if (trap || missStreak >= 3)
            React(Pose.Smirk, trap ? dialogue?.trap : dialogue?.miss);
    }

    private void React(Pose pose, string text)
    {
        reacting = true;
        reactionUntil = Elapsed + 2.2f;
        SetOpponentExpression((int)pose);
        if (txtOpponentDialogue != null)
            txtOpponentDialogue.text = string.IsNullOrWhiteSpace(text) ? sectionLine : text;
    }

    private void UpdateOpponentEvents(float songTime)
    {
        // Keep chart timing, but never let a timed line interrupt a live reaction.
        var events = currentChart?.opponentEvents;
        bool changed = false;
        while (events != null && nextEventIndex < events.Count && events[nextEventIndex].time <= songTime)
        {
            var ev = events[nextEventIndex];
            var lines = dialogue?.sections;
            string line = lines != null && nextEventIndex < lines.Length ? lines[nextEventIndex] : null;
            sectionLine = string.IsNullOrWhiteSpace(line) ? ev.dialogue ?? "" : line;
            nextEventIndex++;
            changed = true;
        }
        if (reacting && Elapsed < reactionUntil) return;
        if (reacting || changed || wasShowingFever != isFeverActive)
        {
            reacting = false;
            wasShowingFever = isFeverActive;
            SetOpponentExpression((int)(isFeverActive ? Pose.Surprised : Pose.Neutral));
            if (txtOpponentDialogue != null) txtOpponentDialogue.text = sectionLine;
        }
    }

    private bool wasShowingFever;

    private void ShowJudgment(string text, Color color)
    {
        JudgeAt = Time.unscaledTime;
        Verdict = text;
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

    private RhythmChart CreateFallbackDemoChart()
    {
        RhythmChart demo = new RhythmChart();
        demo.opponentEvents.Add(new OpponentEventData { time = 0.5f, colorHex = "#4EA8DE", dialogue = "Cẩn thận các nốt đỏ (Trap) và giữ chặt nốt vàng (Hold)!" });

        for (int i = 0; i < 24; i++)
        {
            float t = 1.5f + i * 0.65f;
            int lane = i % 4;
            if (i % 6 == 4)
                demo.notes.Add(new NoteData { time = t, lane = lane, type = 2 });
            else if (i % 5 == 2)
                demo.notes.Add(new NoteData { time = t, lane = lane, type = 1, duration = 0.8f });
            else
                demo.notes.Add(new NoteData { time = t, lane = lane, type = 0 });
        }
        return demo;
    }
    private Sprite[] LoadSortedAvatarSprites(string avatarName)
    {
        if (string.IsNullOrEmpty(avatarName)) return new Sprite[0];
        Sprite[] sprites = Resources.LoadAll<Sprite>($"Icons/{avatarName}");
        if (sprites != null && sprites.Length > 1)
            System.Array.Sort(sprites, (a, b) => a.rect.x.CompareTo(b.rect.x));
        return sprites;
    }

    private void SetOpponentExpression(int index)
    {
        if (imgOpponentAvatar == null || opponentSprites == null || opponentSprites.Length == 0) return;
        int safeIdx = Mathf.Clamp(index, 0, opponentSprites.Length - 1);
        imgOpponentAvatar.sprite = opponentSprites[safeIdx];
        imgOpponentAvatar.color = Color.white;
    }
}
