using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class NPCInteract : MonoBehaviour
{
    [Header("Định Danh Duy Nhất (Khớp với game_database.json)")]
    [SerializeField] private string npcId = "npc_bob";

    [Header("Vị Trí Đứng Của Player Khi Đánh Xong Quay Về")]
    [SerializeField] private Transform returnSpawnPoint;

    [Header("UI Gợi Ý Tương Tác Trên Đầu NPC")]
    [SerializeField] private GameObject interactPrompt;

    private NPCIdleBounce bounceAnim;
    private Collider nearbyPlayer;
    private SphereCollider interactionZone;

    // Disabling the controller during a rescue can skip OnTriggerExit.
    public bool InRange {
        get {
            if (!nearbyPlayer || !nearbyPlayer.enabled || !interactionZone || !interactionZone.enabled) return false;
            Vector3 centre = interactionZone.transform.TransformPoint(interactionZone.center);
            float range = interactionZone.radius * interactionZone.transform.lossyScale.x;
            if (nearbyPlayer.bounds.SqrDistance(centre) <= range * range) return true;
            nearbyPlayer = null;
            return false;
        }
    }
    public string NpcId => npcId;

    private void Awake()
    {
        interactionZone = GetComponent<SphereCollider>();
        bounceAnim = GetComponentInChildren<NPCIdleBounce>();
        if (interactPrompt != null) interactPrompt.SetActive(false);
    }

    private IEnumerator Start()
    {
        if (GameSession.IsReturningFromBattle && GameSession.SelectedNpcId == npcId)
        {
            GameSession.IsReturningFromBattle = false;

            if (!GameSession.IsStagePassed)
            {
                yield return null;
                TeleportPlayerToReturnPoint();
                yield break;
            }

            yield return null;
            TeleportPlayerToReturnPoint();

            NPCData npcData = GameDatabase.GetNPC(npcId);
            if (npcData != null)
            {
                if (bounceAnim != null) bounceAnim.PlayTalkReaction();
                DialogueManager.Instance.StartNPCDialogue(npcData, transform, isBeforeBattle: false, openPreRhythmOnEnd: false);
            }
        }
    }

    private void Update()
    {
        bool isDialogueBusy = DialogueManager.Instance != null && DialogueManager.Instance.IsBusy;
        bool isMenuOpen = VillageUIController.Instance != null && VillageUIController.Instance.IsMenuOpen;
        bool isBlocked = isDialogueBusy || isMenuOpen;

        // Cập nhật ẩn/hiện trước khi return để tự tắt khi đang thoại hoặc mở Menu
        if (interactPrompt != null)
        {
            bool shouldShow = InRange && !isBlocked && !RVInterface.Running;
            if (interactPrompt.activeSelf != shouldShow)
                interactPrompt.SetActive(shouldShow);
        }

        if (isBlocked) return;

        if (InRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if(!RVOrder.Allowed(npcId)){RVSound.Cue("UI_LOCKED",.26f);return;}
            NPCData npcData = GameDatabase.GetNPC(npcId);
            if (npcData == null)
            {
                Debug.LogError($"[NPCInteract] Không tìm thấy NPC ID '{npcId}' trong game_database.json!");
                return;
            }

            if (interactPrompt != null) interactPrompt.SetActive(false);
            if (bounceAnim != null) bounceAnim.PlayTalkReaction();

            bool hasStage = !string.IsNullOrEmpty(npcData.songId);
            bool hasCompleted = hasStage && SaveManager.Current.completedNpcs.Contains(npcId);

            DialogueManager.Instance.StartNPCDialogue(
                npcData,
                transform,
                isBeforeBattle: !hasCompleted,
                openPreRhythmOnEnd: hasStage
            );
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

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) nearbyPlayer = other;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other == nearbyPlayer) nearbyPlayer = null;
    }
}