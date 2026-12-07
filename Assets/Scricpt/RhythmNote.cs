using UnityEngine;

public class RhythmNote : MonoBehaviour
{
    public float targetTime;
    public int lane;

    private RectTransform rectTransform;
    private float spawnY;
    private float hitY;
    private float approachTime;

    public void Init(float targetTime, int lane, float spawnY, float hitY, float approachTime)
    {
        this.targetTime = targetTime;
        this.lane = lane;
        this.spawnY = spawnY;
        this.hitY = hitY;
        this.approachTime = approachTime;
        rectTransform = GetComponent<RectTransform>();
    }

    public void UpdatePosition(float currentSongTime)
    {
        // Tính tỷ lệ tiến độ từ lúc xuất hiện (0.0) tới lúc chạm vạch (1.0)
        float progress = 1f - ((targetTime - currentSongTime) / approachTime);
        float currentY = Mathf.LerpUnclamped(spawnY, hitY, progress);

        Vector2 pos = rectTransform.anchoredPosition;
        pos.y = currentY;
        rectTransform.anchoredPosition = pos;
    }
}