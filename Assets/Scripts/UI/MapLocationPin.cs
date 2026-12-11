using UnityEngine;

public class MapLocationPin : MonoBehaviour
{
    public string locationId; // VD: "loc_gate", "loc_windmill"
    [SerializeField] private GameObject iconCompleted; // Dấu tích xanh
    [SerializeField] private GameObject iconAvailable; // Vòng tròn vàng đang mở
    [SerializeField] private GameObject iconLocked;    // Ổ khóa xám

    public void UpdatePinState(int state) // 0 = Locked, 1 = Available, 2 = Completed
    {
        if (iconLocked != null) iconLocked.SetActive(state == 0);
        if (iconAvailable != null) iconAvailable.SetActive(state == 1);
        if (iconCompleted != null) iconCompleted.SetActive(state == 2);
    }
}