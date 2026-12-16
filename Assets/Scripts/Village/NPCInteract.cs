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
        if (GameSession.IsReturningFromBattle && GameSession.SelectedNpcId == npcId)
        {
            GameSession.IsReturningFromBattle = false;

            // Nếu chưa đạt điểm qua màn -> chỉ đặt lại vị trí đứng ngoài làng, không nói thoại thắng
            if (!GameSession.IsStagePassed)
            {
                yield return null;
                TeleportPlayerToReturnPoint();
                yield break;
            }

            triggered = true;
            yield return null;
            TeleportPlayerToReturnPoint();

            NPCData npcData = GameDatabase.GetNPC(npcId);
            if (npcData != null)
            {
                if (bounceAnim != null) bounceAnim.PlayTalkReaction();
                DialogueManager.Instance.StartNPCDialogue(npcData, transform, isBeforeBattle: false);
            }
        }
    }

    private void TeleportPlayerToReturnPoint()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && returnSpawnPoint != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = returnSpawnPoint.position;
            if (cc != null) cc.enabled = true;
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