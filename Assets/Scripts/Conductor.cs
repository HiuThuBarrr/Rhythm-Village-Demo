using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class Conductor : MonoBehaviour
{
    public static Conductor Instance;

    [Header("Cấu hình Nhạc")]
    public AudioSource musicSource;
    public float songBpm = 120f;
    public float firstBeatOffset = 0f;

    [Header("Tracking Thời gian")]
    public float songPosition;
    public float songPositionInBeats;
    public float secPerBeat;
    public double dspSongTime;

    [Header("Spawn Nốt Nhạc")]
    public GameObject notePrefab;
    public Transform noteSpawnPoint;
    public Transform hitLinePoint;
    public float beatsShownInAdvance = 4f;

    [Header("UI & Feedback")]
    public TextMeshProUGUI scoreTextUI;
    public JudgementEffect feedbackUI;
    public GameObject minigameCanvas;

    [Header("Chế độ Soạn Map (File Chart)")]
    [Tooltip("Tên file lưu map nốt (ví dụ: chart_stage1.txt)")]
    public string chartFileName = "chart_stage1.txt";
    public bool isRecordingMode = false;

    [Header("Map Nốt (Xem trước)")]
    public List<float> songChart = new List<float>();

    private List<float> recordedBeats = new List<float>();
    private Queue<float> notesQueue = new Queue<float>();
    private List<NoteController> activeNotes = new List<NoteController>();
    private int score = 0;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        secPerBeat = 60f / songBpm;
    }

    public void StartSong()
    {
        activeNotes.Clear();
        notesQueue.Clear();
        score = 0;
        UpdateScoreUI();

        if (isRecordingMode)
        {
            recordedBeats.Clear();
            Debug.Log("<color=yellow>=== ĐANG Ở CHẾ ĐỘ SOẠN MAP: BẤM SPACE THEO NHỊP ===</color>");
        }
        else
        {
            // Tự động load map từ file .txt lên để chơi
            LoadChartFromFile();
            foreach (float beat in songChart)
            {
                notesQueue.Enqueue(beat);
            }
        }

        dspSongTime = AudioSettings.dspTime;
        musicSource.Play();
    }

    void Update()
    {
        if (!musicSource.isPlaying) return;

        songPosition = (float)(AudioSettings.dspTime - dspSongTime - firstBeatOffset);
        songPositionInBeats = songPosition / secPerBeat;

        var keyboard = Keyboard.current;

        // KHI SOẠN MAP
        // Trong hàm Update() của Conductor.cs, thay đoạn xử lý isRecordingMode:
        if (isRecordingMode)
        {
            // Bấm Space để ghi nốt
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                float roundedBeat = Mathf.Round(songPositionInBeats * 4f) / 4f;
                recordedBeats.Add(roundedBeat);
                if (feedbackUI != null) feedbackUI.ShowFeedback("REC ●", Color.yellow);
            }

            // BẤM PHÍM ENTER HOẶC ESC ĐỂ LƯU FILE NGAY LẬP TỨC!
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            {
                SaveRecordedChartToFile();
            }

            if (songPosition > musicSource.clip.length)
            {
                SaveRecordedChartToFile();
            }
            return;
        }

        // KHI CHƠI THẬT
        if (notesQueue.Count > 0 && notesQueue.Peek() < songPositionInBeats + beatsShownInAdvance)
        {
            SpawnNote(notesQueue.Dequeue());
        }

        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
        {
            CheckHit();
        }

        if (songPosition > musicSource.clip.length + 1f)
        {
            EndMinigame();
        }
    }

    private void SpawnNote(float targetBeat)
    {
        GameObject newNote = Instantiate(notePrefab, noteSpawnPoint.position, Quaternion.identity, noteSpawnPoint.parent);
        NoteController noteCtrl = newNote.GetComponent<NoteController>();
        noteCtrl.Init(targetBeat, noteSpawnPoint.position, hitLinePoint.position, beatsShownInAdvance);
        activeNotes.Add(noteCtrl);
    }

    private void CheckHit()
    {
        if (activeNotes.Count == 0) return;

        NoteController targetNote = activeNotes[0];
        if (targetNote == null)
        {
            activeNotes.RemoveAt(0);
            return;
        }

        float targetTime = targetNote.assignedBeat * secPerBeat;
        float timeDiff = Mathf.Abs(songPosition - targetTime);

        if (timeDiff <= 0.12f)
        {
            score += 100;
            UpdateScoreUI();
            if (feedbackUI != null) feedbackUI.ShowFeedback("PERFECT!", new Color(0.2f, 1f, 1f));
            HitSuccess(targetNote);
        }
        else if (timeDiff <= 0.25f)
        {
            score += 50;
            UpdateScoreUI();
            if (feedbackUI != null) feedbackUI.ShowFeedback("GOOD", Color.green);
            HitSuccess(targetNote);
        }
        else
        {
            if (feedbackUI != null) feedbackUI.ShowFeedback("BAD", Color.red);
        }
    }

    private void HitSuccess(NoteController note)
    {
        note.wasHit = true;
        activeNotes.Remove(note);
        Destroy(note.gameObject);
    }

    public void OnNoteMiss(NoteController note)
    {
        if (feedbackUI != null) feedbackUI.ShowFeedback("MISS", Color.gray);
        activeNotes.Remove(note);
    }

    private void UpdateScoreUI()
    {
        if (scoreTextUI != null) scoreTextUI.text = $"SCORE: {score}";
    }

    // GHI THẲNG VÀO FILE Ổ CỨNG (KHÔNG SỢ BỊ RESET KHI DỪNG PLAY)
    private void SaveRecordedChartToFile()
    {
        string filePath = Path.Combine(Application.dataPath, chartFileName);
        string data = string.Join(",", recordedBeats);
        File.WriteAllText(filePath, data);

        Debug.Log($"<color=green><b>✔ ĐÃ LƯU FILE THÀNH CÔNG VỚI {recordedBeats.Count} NỐT!</b></color>");
        
    #if UNITY_EDITOR
        UnityEditor.AssetDatabase.Refresh(); // Ép Unity hiển thị file ngay lập tức
    #endif

        musicSource.Stop();
    }

    // ĐỌC FILE LÊN KHI CHƠI THẬT
    private void LoadChartFromFile()
    {
        string filePath = Path.Combine(Application.dataPath, chartFileName);
        songChart.Clear();

        if (File.Exists(filePath))
        {
            string content = File.ReadAllText(filePath);
            if (!string.IsNullOrEmpty(content))
            {
                string[] parts = content.Split(',');
                foreach (string p in parts)
                {
                    if (float.TryParse(p.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float beat))
                    {
                        songChart.Add(beat);
                    }
                }
                Debug.Log($"<color=cyan>Đã load thành công {songChart.Count} nốt từ file {chartFileName}!</color>");
            }
        }
        else
        {
            Debug.LogWarning($"Chưa tìm thấy file {chartFileName}, dùng nốt mặc định!");
        }
    }

    private void EndMinigame()
    {
        if (minigameCanvas != null) minigameCanvas.SetActive(false);
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) player.GetComponent<PlayerMovement25D>().canMove = true;
    }
}