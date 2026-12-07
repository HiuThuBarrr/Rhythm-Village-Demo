using UnityEngine;
using UnityEngine.InputSystem;

public class DebugTest : MonoBehaviour
{
    public int clickCount = 0;
    public string message = "Chưa bấm phím K";

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.kKey.wasPressedThisFrame)
        {
            ProcessClick();
        }
    }

    private void ProcessClick()
    {
        clickCount += 1;
        message = $"Đã bấm phím K lần thứ {clickCount}";

        // ĐẶT BREAKPOINT (CHẤM ĐỎ) TẠI DÒNG NÀY TRONG VS CODE
        int calculatedValue = clickCount * 100;

        Debug.Log($"[LOG DEBUG]: {message} | Điểm tính toán: {calculatedValue}");
    }
}