using System.Collections;
using UnityEngine;
using TMPro;

public class JudgementEffect : MonoBehaviour
{
    private TextMeshProUGUI tmpText;
    private Coroutine popRoutine;

    void Awake()
    {
        tmpText = GetComponent<TextMeshProUGUI>();
        tmpText.text = "";
    }

    public void ShowFeedback(string text, Color color)
    {
        tmpText.text = text;
        tmpText.color = color;

        if (popRoutine != null) StopCoroutine(popRoutine);
        popRoutine = StartCoroutine(AnimatePop());
    }

    private IEnumerator AnimatePop()
    {
        // Phóng to chữ lên 1.4 lần rồi co lại 1.0 và mờ dần
        float elapsed = 0f;
        float duration = 0.35f;

        Vector3 startScale = Vector3.one * 1.5f;
        Vector3 endScale = Vector3.one;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // Hiệu ứng nảy scale
            transform.localScale = Vector3.Lerp(startScale, endScale, t);
            yield return null;
        }

        transform.localScale = endScale;
        yield return new WaitForSeconds(0.2f);
        tmpText.text = ""; // Xóa chữ sau khi hiện xong
    }
}