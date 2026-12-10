using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class NPCInteract : MonoBehaviour
{
    [Header("Định Danh Duy Nhất (Khớp với game_database.json)")]
    [SerializeField] private string npcId = "npc_bob";

    [Header("Vị Trí Đứng Của Player Khi Đánh Xong Quay Về")]
    [SerializeField] private Transform returnSpawnPoint;

    private NPCIdleBounce bounceAnim;
    private bool playerInRange = false;
    private bool triggered = false;

    public string NpcId => npcId;

    private void Awake()
    {
        bounceAnim = GetComponentInChildren<NPCIdleBounce>();
    }

    private IEnumerator Start()
    {
        // Kiểm tra nếu người chơi vừa hoàn thành màn nhạc của NPC này từ RhythmScene quay về
        if (GameSession.IsReturningFromBattle && GameSession.SelectedNpcId == npcId)
        {
            GameSession.IsReturningFromBattle = false;
            triggered = true;

            yield return null; // Đợi 1 frame cho DialogueManager và Player khởi tạo xong

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null && returnSpawnPoint != null)
            {
                CharacterController cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = returnSpawnPoint.position;
                if (cc != null) cc.enabled = true;
            }

            NPCData npcData = GameDatabase.GetNPC(npcId);
            if (npcData != null)
            {
                if (bounceAnim != null) bounceAnim.PlayTalkReaction();
                DialogueManager.Instance.StartNPCDialogue(npcData, transform, isBeforeBattle: false);
            }
        }
    }

    private void Update()
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsBusy) return;

        if (playerInRange && !triggered && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            NPCData npcData = GameDatabase.GetNPC(npcId);
            if (npcData == null)
            {
                Debug.LogError($"[NPCInteract] Không tìm thấy NPC ID '{npcId}' trong game_database.json!");
                return;
            }

            triggered = true;
            if (bounceAnim != null) bounceAnim.PlayTalkReaction();

            // Nếu đã thắng NPC này rồi -> chỉ nói lời thoại sau trận (không mở bảng đấu lại từ thoại, hoặc cho phép đấu lại tùy ý)
            bool hasCompleted = SaveManager.Current.completedNpcs.Contains(npcId);
            DialogueManager.Instance.StartNPCDialogue(npcData, transform, isBeforeBattle: !hasCompleted);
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