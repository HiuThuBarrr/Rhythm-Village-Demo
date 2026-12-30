using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using TMPro;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("Camera & Player")]
    [SerializeField] private CinemachineCamera dialogueCam;
    [SerializeField] private PlayerMovement25D playerMovement;

    [Header("UI Bảng Thoại")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private Image imgNpcAvatar; // <-- Thêm Image Avatar vào đây
    [Header("Biểu Cảm Avatar (0 = trái cùng ... 4 = phải cùng)")]
    [SerializeField] private int beforeBattleExpression = 0;
    [SerializeField] private int afterBattleExpression = 4;
    [SerializeField] private TextMeshProUGUI txtNpcName;
    [SerializeField] private TextMeshProUGUI txtContent;

    [Header("Kết Nối Màn Chuẩn Bị Rhythm")]
    [SerializeField] private PreRhythmController preRhythmController;
    private int dialogueEndFrame = -1;

        // Báo bận nếu đang thoại HOẶC đang mở bảng chuẩn bị vào nhạc
    public bool IsBusy => isTalking
                       || (preRhythmController != null && preRhythmController.IsOpen)
                       || Time.frameCount == dialogueEndFrame;

    private Transform focusPoint;
    private Queue<string> sentences = new Queue<string>();
    private NPCData currentNpcData;
    private bool openPreRhythmAfterDialogue = false;
    private bool isTalking = false;
    public bool Talking => isTalking;
    public NPCData Speaker => currentNpcData;
    public Sprite Portrait => imgNpcAvatar != null ? imgNpcAvatar.sprite : null;
    public string Sentence { get; private set; }
    public int LineCount { get; private set; }
    public int LineIndex => LineCount - sentences.Count;
    public int Visible => Mathf.FloorToInt((Time.unscaledTime-lineSince)*54f);
    float lineSince;
    private int dialogueStartFrame = -1;


    private void Awake()
    {
        Instance = this;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        focusPoint = new GameObject("DialogueFocusPoint").transform;
    }

    public void StartNPCDialogue(NPCData npcData, Transform npcTransform, bool isBeforeBattle, bool openPreRhythmOnEnd = false)
    {
        if (npcData == null) return;

        currentNpcData = npcData;

        bool hasRhythmStage = !string.IsNullOrEmpty(npcData.songId);
        bool waiting = hasRhythmStage && !RVOrder.Allowed(npcData.id);
        openPreRhythmAfterDialogue = openPreRhythmOnEnd && hasRhythmStage && !waiting;

        // A conversation is always available. Only the challenge depends on quest order.
        string[] lines = (!hasRhythmStage || isBeforeBattle) ? npcData.dialogueBefore : npcData.dialogueAfter;
        if (waiting)
        {
            string next = GameDatabase.GetNPC(RVOrder.Next?.targetNpcId)?.name ?? "người giao nhiệm vụ";
            string greeting = string.IsNullOrWhiteSpace(npcData.dialogueLocked)
                ? "Gặp {next} trước nhé. Xong rồi mình cùng chơi một bản!" : npcData.dialogueLocked;
            lines = new[] { greeting.Replace("{next}", next) };
        }

        if (lines == null || lines.Length == 0)
        {
            FocusCameraOnPair(npcTransform);
            if (openPreRhythmAfterDialogue && preRhythmController != null)
                preRhythmController.OpenPanel(npcData);
            else
                ReturnControlToPlayer();
            return;
        }

        isTalking = true;
        dialogueStartFrame = Time.frameCount; // Chặn lỗi skip câu 0 trong cùng 1 frame bấm E

        FocusCameraOnPair(npcTransform);

        if (txtNpcName != null) txtNpcName.text = npcData.name;
        if (imgNpcAvatar != null)
        {
            Sprite[] sprites = LoadSortedAvatarSprites(npcData.avatar);
            if (sprites.Length > 0)
            {
                int targetIdx = (waiting || !hasRhythmStage || isBeforeBattle) ? beforeBattleExpression : afterBattleExpression;
                imgNpcAvatar.sprite = sprites[Mathf.Clamp(targetIdx, 0, sprites.Length - 1)];
                imgNpcAvatar.color = Color.white;
                imgNpcAvatar.preserveAspect = true;
                imgNpcAvatar.enabled = true;
            }
            else
            {
                imgNpcAvatar.enabled = false;
            }
        }
        LineCount = lines.Length;
        sentences.Clear();
        foreach (string line in lines)
        {
            sentences.Enqueue(line);
        }

        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        DisplayNextSentence();
    }

    private void FocusCameraOnPair(Transform npcTransform)
    {
        if (playerMovement != null)
        {
            playerMovement.canMove = false;
            Vector3 lookDir = npcTransform.position - playerMovement.transform.position;
            lookDir.y = 0f;
            if (lookDir != Vector3.zero)
                playerMovement.transform.rotation = Quaternion.LookRotation(lookDir);

            focusPoint.position = (playerMovement.transform.position + npcTransform.position) / 2f;
        }
        else
        {
            focusPoint.position = npcTransform.position;
        }

        if (dialogueCam != null)
        {
            var target = dialogueCam.Target;
            target.TrackingTarget = focusPoint;
            target.CustomLookAtTarget = false;
            dialogueCam.Target = target;
            dialogueCam.Priority = 20;
        }
    }

    private void Update()
    {
        if (!isTalking) return;
        if (Time.frameCount == dialogueStartFrame) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            openPreRhythmAfterDialogue = false;
            EndDialogue();
            return;
        }
        bool nextPressed = (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
                        || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        if(nextPressed && RVInterface.Running && !SettingsManager.Current.reduceShakeAndFlash && Visible < (Sentence?.Length ?? 0))
        {
            lineSince -= 1000f;
            return;
        }
        if (nextPressed)
        {
            DisplayNextSentence();
        }
    }

    public void DisplayNextSentence()
    {
        if (sentences.Count == 0)
        {
            EndDialogue();
            return;
        }

        Sentence = sentences.Dequeue();
        lineSince = Time.unscaledTime;
        if (txtContent != null) txtContent.text = Sentence;
    }

    private void EndDialogue()
    {
        isTalking = false;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);

        if (openPreRhythmAfterDialogue && preRhythmController != null)
        {
            // Giữ nguyên góc zoom camera và mở bảng thông tin bài hát
            preRhythmController.OpenPanel(currentNpcData);
            if (!preRhythmController.IsOpen) // Nếu mở thất bại thì trả quyền về cho người chơi
                ReturnControlToPlayer();
        }
        else
        {
            ReturnControlToPlayer();
        }
    }

    public void ReturnControlToPlayer()
    {
        dialogueEndFrame = Time.frameCount;
        if (dialogueCam != null) dialogueCam.Priority = 0;
        if (playerMovement != null) playerMovement.canMove = true;
    }
    private Sprite[] LoadSortedAvatarSprites(string avatarName)
    {
        if (string.IsNullOrEmpty(avatarName)) return new Sprite[0];
        Sprite[] sprites = Resources.LoadAll<Sprite>($"Icons/{avatarName}");
        if (sprites != null && sprites.Length > 1)
            System.Array.Sort(sprites, (a, b) => a.rect.x.CompareTo(b.rect.x));
        return sprites;
    }
}