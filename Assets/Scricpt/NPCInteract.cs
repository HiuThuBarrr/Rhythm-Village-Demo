using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class NPCInteract : MonoBehaviour
{
    [Header("Định Danh & Vị Trí Trả Nhân Vật")]
    public string npcId = "NPC_Bob";
    [SerializeField] private Transform returnSpawnPoint;

    [Header("1. Thoại Trước Khi Đấu")]
    [SerializeField] private string npcName = "Bác Chủ Nhà Trọ Bob";
    [TextArea(2, 4)]
    [SerializeField] private string[] preBattleLines;
    [SerializeField] private string rhythmSceneName = "Rhythm_Stage_01";

    [Header("2. Thoại Sau Khi Thắng & Phần Thưởng")]
    [TextArea(2, 4)]
    [SerializeField] private string[] postBattleLines;
    [SerializeField] private string rewardItemName = "Cọ Vẽ Giai Điệu";

    private NPCIdleBounce bounceAnim;
    private bool playerInRange = false;
    private bool triggered = false;

    private void Awake()
    {
        // Tự động tìm script nhún trên VisualPivot con
        bounceAnim = GetComponentInChildren<NPCIdleBounce>();
    }

    private IEnumerator Start()
    {
        if (GameSessionState.isReturningFromBattle && GameSessionState.currentNpcId == npcId)
        {
            GameSessionState.isReturningFromBattle = false;
            GameSessionState.completedNpcs.Add(npcId);
            triggered = true;

            yield return null;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null && returnSpawnPoint != null)
            {
                CharacterController cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = returnSpawnPoint.position;
                if (cc != null) cc.enabled = true;
            }

            if (bounceAnim != null) bounceAnim.PlayTalkReaction();
            DialogueManager.Instance.StartPostBattleDialogue(npcName, postBattleLines, transform, rewardItemName);
        }
    }

    private void Update()
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsBusy) return;

        if (playerInRange && !triggered && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            triggered = true;

            // Kích hoạt cú nảy phản hồi ngay khi ấn E
            if (bounceAnim != null) bounceAnim.PlayTalkReaction();

            if (GameSessionState.completedNpcs.Contains(npcId))
            {
                DialogueManager.Instance.StartDialogue(npcName, postBattleLines, transform, "");
            }
            else
            {
                GameSessionState.currentNpcId = npcId;
                DialogueManager.Instance.StartDialogue(npcName, preBattleLines, transform, rhythmSceneName);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) playerInRange = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            triggered = false;
        }
    }
}