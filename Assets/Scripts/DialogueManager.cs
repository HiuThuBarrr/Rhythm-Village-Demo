using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;
using TMPro;
using System.Collections.Generic;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;
    public bool IsBusy => isTalking || isShowingReward; // Báo hiệu đang thoại hoặc đang hiện bảng thưởng

    [Header("Camera & Player")]
    [SerializeField] private CinemachineCamera dialogueCam;
    [SerializeField] private PlayerMovement25D playerMovement;

    [Header("UI Bảng Thoại")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI contentText;

    [Header("UI Bảng Nhận Thưởng")]
    [SerializeField] private GameObject rewardPanel;
    [SerializeField] private TextMeshProUGUI rewardItemText;

    private Transform focusPoint;
    private Queue<string> sentences = new Queue<string>();
    private string targetRhythmScene;
    private string pendingRewardItem = "";
    private bool isTalking = false;
    private bool isShowingReward = false;
    private int dialogueStartFrame = -1;


    private void Awake()
    {
        Instance = this;
        dialoguePanel.SetActive(false);
        if (rewardPanel != null) rewardPanel.SetActive(false);
        focusPoint = new GameObject("DialogueFocusPoint").transform;
    }

    // Thoại thường / Thoại trước trận đấu
    public void StartDialogue(string npcName, string[] lines, Transform npcTransform, string sceneToLoad)
    {
        pendingRewardItem = "";
        SetupDialogue(npcName, lines, npcTransform, sceneToLoad);
    }

    // Thoại sau khi thắng trận (có kèm phần thưởng ở cuối)
    public void StartPostBattleDialogue(string npcName, string[] lines, Transform npcTransform, string rewardItem)
    {
        pendingRewardItem = rewardItem;
        SetupDialogue(npcName, lines, npcTransform, "");
    }

    private void SetupDialogue(string npcName, string[] lines, Transform npcTransform, string sceneToLoad)
    {
        isTalking = true;
        dialogueStartFrame = Time.frameCount; // Ghi nhận khung hình vừa mở thoại
        targetRhythmScene = sceneToLoad;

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

        var target = dialogueCam.Target;
        target.TrackingTarget = focusPoint;
        target.CustomLookAtTarget = false;
        dialogueCam.Target = target;
        dialogueCam.Priority = 20;

        nameText.text = npcName;
        sentences.Clear();
        foreach (string line in lines) sentences.Enqueue(line);

        dialoguePanel.SetActive(true);
        DisplayNextSentence();
    }

    private void Update()
    {
        // Bỏ qua input trong chính khung hình vừa kích hoạt mở thoại
        if (Time.frameCount == dialogueStartFrame) return;

        bool nextPressed = (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
                        || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        if (!nextPressed) return;

        if (isShowingReward)
        {
            CloseRewardPopup();
            return;
        }

        if (isTalking)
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
        contentText.text = sentences.Dequeue();
    }

    private void EndDialogue()
    {
        isTalking = false;
        dialoguePanel.SetActive(false);

        if (!string.IsNullOrEmpty(targetRhythmScene))
        {
            SceneManager.LoadScene(targetRhythmScene);
        }
        else if (!string.IsNullOrEmpty(pendingRewardItem) && rewardPanel != null)
        {
            // Hiện bảng thông báo nhận thưởng trước khi trả lại camera
            isShowingReward = true;
            rewardItemText.text = $"{pendingRewardItem}\n<size=20><color=#AAAAAA>[Bấm E để cất vào túi]</color></size>";
            rewardPanel.SetActive(true);
        }
        else
        {
            ReturnControlToPlayer();
        }
    }

    private void CloseRewardPopup()
    {
        isShowingReward = false;
        pendingRewardItem = "";
        if (rewardPanel != null) rewardPanel.SetActive(false);
        ReturnControlToPlayer();
    }

    private void ReturnControlToPlayer()
    {
        dialogueCam.Priority = 0;
        if (playerMovement != null) playerMovement.canMove = true;
    }
}