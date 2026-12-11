using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CollectionSlotUI : MonoBehaviour
{
    [SerializeField] private Button btnSlot;
    [SerializeField] private Image imgIcon;
    [SerializeField] private TextMeshProUGUI txtName;
    [SerializeField] private GameObject badgeNew;      // Nhãn "MỚI"
    [SerializeField] private GameObject badgeEquipped; // Dấu tích đang trang bị
    [SerializeField] private GameObject lockedOverlay; // Lớp phủ tối khi chưa mở khóa

    private ItemData boundItem;
    private bool isUnlocked;
    private CollectionTabController owner;

    public void Setup(ItemData item, bool unlocked, bool isNew, bool isEquipped, CollectionTabController controller)
    {
        boundItem = item;
        isUnlocked = unlocked;
        owner = controller;

        if (item == null)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);
        if (txtName != null) txtName.text = unlocked ? item.name : "???";
        if (badgeNew != null) badgeNew.SetActive(unlocked && isNew);
        if (badgeEquipped != null) badgeEquipped.SetActive(unlocked && isEquipped);
        if (lockedOverlay != null) lockedOverlay.SetActive(!unlocked);

        if (imgIcon != null)
        {
            Sprite sp = Resources.Load<Sprite>($"Icons/{item.icon}");
            if (sp != null) imgIcon.sprite = sp;
            imgIcon.color = unlocked ? Color.white : new Color(0.2f, 0.2f, 0.2f, 0.7f);
        }

        if (btnSlot != null)
        {
            btnSlot.onClick.RemoveAllListeners();
            btnSlot.onClick.AddListener(() => owner.SelectItem(boundItem, isUnlocked));
        }
    }
}