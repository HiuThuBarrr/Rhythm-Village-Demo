using UnityEngine;

public class InteractPromptBillboard : MonoBehaviour
{
    [Header("Hiệu Ứng Nhún Nhẹ")]
    [SerializeField] private bool enableFloat = true;
    [SerializeField] private float floatAmplitude = 0.08f;
    [SerializeField] private float floatSpeed = 3f;

    private Camera mainCam;
    private Vector3 baseLocalPos;

    private void Awake()
    {
        baseLocalPos = transform.localPosition;
        mainCam = Camera.main;
    }

    private void LateUpdate()
    {
        if (mainCam == null)
            mainCam = Camera.main;

        if (mainCam != null)
            transform.rotation = mainCam.transform.rotation;

        if (enableFloat)
        {
            float offsetY = Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
            transform.localPosition = baseLocalPos + Vector3.up * offsetY;
        }
    }
}