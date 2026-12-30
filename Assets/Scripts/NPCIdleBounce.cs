using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class NPCIdleBounce : MonoBehaviour
{
    [Header("Thông Số Nhún Nhảy")]
    [SerializeField] private float squashY = 0.80f;
    [SerializeField] private float stretchXZ = 1.15f;
    [SerializeField] private float beatDuration = 0.4f;
    [SerializeField] private float tiltAngle = 5f;

    [Header("Chống Thụt Sàn")]
    [SerializeField] private bool keepFeetGrounded = true;
    [SerializeField] private float extraFootLift = 0f; // Tăng nhẹ (VD: 0.02 - 0.1) nếu gốc NPC đặt hơi thấp dưới mặt đất

    private Vector3 originalScale;
    private Vector3 originalEuler;
    private Vector3 originalLocalPos;
    private Tween scaleTween;
    private Tween rotateTween;
    private Tween punchTween;

    private Renderer[] bodyRenderers;
    private float restFootOffsetFromParent;
    private bool hasFootAnchor;

    private void Start()
    {
        originalScale = transform.localScale;
        originalEuler = transform.localEulerAngles; // Lưu lại góc xoay ban đầu trong Scene
        originalLocalPos = transform.localPosition;

        CacheRestFootAnchor();
        StartBounceLoop();
    }
    // Lưu lại vị trí chân khi NPC đứng yên để giữ chân không bị tụt xuống đất
    private void CacheRestFootAnchor()
    {
        Renderer[] allRenderers = GetComponentsInChildren<Renderer>(true);
        var validRenderers = new List<Renderer>(allRenderers.Length);

        foreach (Renderer r in allRenderers)
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (r.GetComponentInParent<Canvas>() != null) continue;
            validRenderers.Add(r);
        }

        bodyRenderers = validRenderers.ToArray();

        if (TryGetBottomWorldY(out float restBottomY))
        {
            float parentWorldY = transform.parent != null ? transform.parent.position.y : 0f;
            restFootOffsetFromParent = restBottomY - parentWorldY;
            hasFootAnchor = true;
        }
    }

    private bool TryGetBottomWorldY(out float minY)
    {
        minY = float.PositiveInfinity;
        if (bodyRenderers == null || bodyRenderers.Length == 0) return false;

        foreach (Renderer r in bodyRenderers)
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            float bMinY = r.bounds.min.y;
            if (bMinY < minY) minY = bMinY;
        }

        return !float.IsInfinity(minY);
    }

    private void LateUpdate()
    {
        if (!keepFeetGrounded || !hasFootAnchor) return;
        if (!TryGetBottomWorldY(out float currentBottomY)) return;

        float parentWorldY = transform.parent != null ? transform.parent.position.y : 0f;
        float targetBottomY = parentWorldY + restFootOffsetFromParent + extraFootLift;
        float deltaY = targetBottomY - currentBottomY;

        if (Mathf.Abs(deltaY) > 0.0001f)
        {
            Vector3 worldPos = transform.position;
            worldPos.y += deltaY;
            transform.position = worldPos;
        }
    }

    public void StartBounceLoop()
    {
        scaleTween?.Kill();
        rotateTween?.Kill();

        transform.localScale = originalScale;
        transform.localPosition = originalLocalPos;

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

        punchTween = transform.DOPunchScale(new Vector3(-0.15f, 0.28f, -0.15f), 0.35f, 5, 0.7f)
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