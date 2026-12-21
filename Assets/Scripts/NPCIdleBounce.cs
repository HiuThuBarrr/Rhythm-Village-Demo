using UnityEngine;
using DG.Tweening;

public class NPCIdleBounce : MonoBehaviour
{
    [Header("Thông Số Nhún Nhảy")]
    [SerializeField] private float squashY = 0.80f;
    [SerializeField] private float stretchXZ = 1.15f;
    [SerializeField] private float beatDuration = 0.4f;
    [SerializeField] private float tiltAngle = 5f;

    private Vector3 originalScale;
    private Vector3 originalEuler;
    private Tween scaleTween;
    private Tween rotateTween;
    private Tween punchTween;

    private void Start()
    {
        squashY=.993f;stretchXZ=1f;tiltAngle=.6f;beatDuration=.94f;
        originalScale = transform.localScale;
        originalEuler = transform.localEulerAngles; // Lưu lại góc xoay ban đầu trong Scene
        StartBounceLoop();
    }

    public void StartBounceLoop()
    {
        scaleTween?.Kill();
        rotateTween?.Kill();

        transform.localScale = originalScale;

        Vector3 targetScale = new Vector3(
            originalScale.x * stretchXZ,
            originalScale.y * squashY,
            originalScale.z * stretchXZ
        );

        scaleTween = transform.DOScale(targetScale, beatDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);

        if (tiltAngle > 0f)
        {
            // Giữ nguyên trục X, Y gốc và chỉ nghiêng trục Z
            transform.localEulerAngles = new Vector3(originalEuler.x, originalEuler.y, originalEuler.z - tiltAngle);
            Vector3 targetEuler = new Vector3(originalEuler.x, originalEuler.y, originalEuler.z + tiltAngle);

            rotateTween = transform.DOLocalRotate(targetEuler, beatDuration * 2f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }
    }

    public void PlayTalkReaction()
    {
        scaleTween?.Pause();
        punchTween?.Kill();
        transform.localScale = originalScale;

        punchTween = transform.DOPunchScale(new Vector3(-.01f,.035f,-.01f), 0.35f, 5, 0.7f)
            .OnComplete(() =>
            {
                transform.localScale = originalScale;
                scaleTween?.Play();
            });
    }

    private void OnDestroy()
    {
        scaleTween?.Kill();
        rotateTween?.Kill();
        punchTween?.Kill();
        transform.DOKill();
    }
}