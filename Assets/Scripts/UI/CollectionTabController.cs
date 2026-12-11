using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CollectionTabController : MonoBehaviour
{
    [Header("Nút Lọc Danh Mục")]
    [SerializeField] private Button btnFilterAll;
    [SerializeField] private Button btnFilterInstrument;
    [SerializeField] private Button btnFilterAccessory;
    [SerializeField] private Button btnFilterRelic;

    [Header("Lưới 12 Ô Kỷ Vật")]
    [SerializeField] private CollectionSlotUI[] slots; // Kéo 12 ô trong Grid vào đây

    [Header("Bảng Chi Tiết Bên Phải")]
    [SerializeField] private TextMeshProUGUI txtDetailCategory;
    [SerializeField] private GameObject badgeDetailNew;
    [SerializeField] private Image imgDetailIcon;
    [SerializeField] private TextMeshProUGUI txtDetailName;
    [SerializeField] private TextMeshProUGUI txtDetailDesc;
    [SerializeField] private TextMeshProUGUI txtDetailSource;
    [SerializeField] private Button btnEquip;
    [SerializeField] private TextMeshProUGUI txtBtnEquip;

    private string currentCategory = "ALL";
    private ItemData selectedItem;

    private void Awake()
    {
        if (btnFilterAll != null) btnFilterAll.onClick.AddListener(() => SetFilter("ALL"));
        if (btnFilterInstrument != null) btnFilterInstrument.onClick.AddListener(() => SetFilter("Instrument"));
        if (btnFilterAccessory != null) btnFilterAccessory.onClick.AddListener(() => SetFilter("Accessory"));
        if (btnFilterRelic != null) btnFilterRelic.onClick.AddListener(() => SetFilter("Relic"));
        if (btnEquip != null) btnEquip.onClick.AddListener(OnEquipClicked);
    }

    public void SetFilter(string category)
    {
        currentCategory = category;
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (GameDatabase.Data?.items == null) return;

        List<ItemData> filtered = GameDatabase.Data.items
            .Where(i => currentCategory == "ALL" || i.category == currentCategory)
            .ToList();

        for (int i = 0; i < slots.Length; i++)
        {
            if (i < filtered.Count)
            {
                ItemData item = filtered[i];
                bool unlocked = SaveManager.Current.unlockedItems.Contains(item.id);
                bool isNew = SaveManager.Current.newlyUnlockedItems.Contains(item.id);
                bool equipped = SaveManager.Current.equippedAccessoryId == item.id;
                slots[i].Setup(item, unlocked, isNew, equipped, this);
            }
            else
            {
                slots[i].Setup(null, false, false, false, this);
            }
        }

        if (filtered.Count > 0)
        {
            ItemData first = filtered[0];
            SelectItem(first, SaveManager.Current.unlockedItems.Contains(first.id));
        }
    }

    public void SelectItem(ItemData item, bool unlocked)
    {
        selectedItem = item;

        // Xóa trạng thái "MỚI" khi người chơi bấm vào xem món đồ đã mở khóa
        if (unlocked && SaveManager.Current.newlyUnlockedItems.Contains(item.id))
        {
            SaveManager.Current.newlyUnlockedItems.Remove(item.id);
            SaveManager.SaveGame();
        }

        if (txtDetailCategory != null) txtDetailCategory.text = TranslateCategory(item.category);
        if (badgeDetailNew != null) badgeDetailNew.SetActive(false);

        if (imgDetailIcon != null)
        {
            Sprite sp = Resources.Load<Sprite>($"Icons/{item.icon}");
            if (sp != null) imgDetailIcon.sprite = sp;
            imgDetailIcon.color = unlocked ? Color.white : new Color(0.15f, 0.15f, 0.15f, 0.8f);
        }

        if (txtDetailName != null) txtDetailName.text = unlocked ? item.name.ToUpper() : "CHƯA MỞ KHÓA";
        if (txtDetailDesc != null) txtDetailDesc.text = unlocked ? item.description : "Hãy hoàn thành các thử thách giai điệu trong làng để tìm thấy kỷ vật này.";
        if (txtDetailSource != null) txtDetailSource.text = unlocked ? item.sourceText : "";

        if (btnEquip != null)
        {
            btnEquip.gameObject.SetActive(unlocked && item.category == "Accessory");
            bool isEquipped = SaveManager.Current.equippedAccessoryId == item.id;
            if (txtBtnEquip != null) txtBtnEquip.text = isEquipped ? "ĐANG TRANG BỊ" : "TRANG BỊ";
        }
    }

    private void OnEquipClicked()
    {
        if (selectedItem == null) return;
        SaveManager.Current.equippedAccessoryId =
            (SaveManager.Current.equippedAccessoryId == selectedItem.id) ? "" : selectedItem.id;
        SaveManager.SaveGame();
        RefreshUI();
    }

    private string TranslateCategory(string cat) => cat switch
    {
        "Instrument" => "NHẠC CỤ",
        "Accessory" => "PHỤ KIỆN",
        "Relic" => "KỲ VẬT",
        _ => "KỶ VẬT"
    };
}