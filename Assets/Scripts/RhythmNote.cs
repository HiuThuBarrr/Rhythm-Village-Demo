using UnityEngine;
using UnityEngine.UI;

public class RhythmNote : MonoBehaviour
{
    [Header("Thành Phần Visual")]
    [SerializeField] private Image imgHead;
    [SerializeField] private RectTransform holdTail;
    [SerializeField] private Image imgTail;

    [Header("Màu Phân Biệt Loại Nốt")]
    [SerializeField] private Color tapColor = new Color(0.25f, 0.85f, 1f);
    [SerializeField] private Color holdColor = new Color(1f, 0.82f, 0.2f);
    [SerializeField] private Color trapColor = new Color(1f, 0.22f, 0.22f);

    [HideInInspector] public float targetTime;
    [HideInInspector] public int lane;
    [HideInInspector] public int noteType; // 0: Tap, 1: Hold, 2: Trap
    [HideInInspector] public float duration;
    [HideInInspector] public bool isBeingHeld = false;

    private float spawnY;
    private float hitY;
    private float approachTime;
    private float scrollSpeed;
    private RectTransform rectTransform;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    public void Init(float targetTime, int lane, int type, float duration, float spawnY, float hitY, float approachTime)
    {
        this.targetTime = targetTime;
        this.lane = lane;
        this.noteType = type;
        this.duration = duration;
        this.spawnY = spawnY;
        this.hitY = hitY;
        this.approachTime = approachTime;
        this.isBeingHeld = false;

        // Tính tốc độ rơi (pixel / giây) để kéo dài đuôi Hold khớp chính xác với thời gian
        if (RVInterface.Running && imgHead != null)
        {
            tapColor = holdColor = trapColor = Color.white;
            imgHead.sprite = RVInterface.Art(type==2 ? "Trap" : "Tap");
            imgHead.type = Image.Type.Simple;
            imgHead.raycastTarget = false;
            rectTransform.sizeDelta = type==2 ? new Vector2(68,68) : new Vector2(136,28);
            if (holdTail != null)
            {
                holdTail.anchoredPosition = new Vector2(0,0);
                holdTail.sizeDelta = new Vector2(124,0);
            }
        }
        scrollSpeed = Mathf.Abs(spawnY - hitY) / Mathf.Max(0.01f, approachTime);

        if (noteType == 1) // Hold Note
        {
            if (imgHead != null) imgHead.color = holdColor;
            if (imgTail != null)
            {
                imgTail.color = RVInterface.Running ? new Color(1f,.85f,.57f,.35f) : new Color(holdColor.r, holdColor.g, holdColor.b, 0.65f);
                if (RVInterface.Running) {
                    var end = new GameObject("Hold end", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    end.transform.SetParent(holdTail,false);
                    end.rectTransform.anchorMin=end.rectTransform.anchorMax=new Vector2(.5f,1);
                    end.rectTransform.sizeDelta=new Vector2(130,6);
                    end.color=new Color(1,.86f,.6f); end.raycastTarget=false;
                }
            }
            if (holdTail != null)
            {
                holdTail.gameObject.SetActive(true);
                holdTail.sizeDelta = new Vector2(holdTail.sizeDelta.x, duration * scrollSpeed);
            }
        }
        else if (noteType == 2) // Trap Note
        {
            if (imgHead != null) imgHead.color = trapColor;
            if (holdTail != null) holdTail.gameObject.SetActive(false);
        }
        else // Tap Note
        {
            if (imgHead != null) imgHead.color = tapColor;
            if (holdTail != null) holdTail.gameObject.SetActive(false);
        }
    }

    public void UpdatePosition(float songTime)
    {
        if (isBeingHeld && noteType == 1)
        {
            // Ghim đầu nốt tại vạch HitLine và thu ngắn phần đuôi theo thời gian còn lại
            Vector2 pos = rectTransform.anchoredPosition;
            pos.y = hitY;
            rectTransform.anchoredPosition = pos;

            float remainingTime = Mathf.Max(0f, (targetTime + duration) - songTime);
            if (holdTail != null)
                holdTail.sizeDelta = new Vector2(holdTail.sizeDelta.x, remainingTime * scrollSpeed);
            return;
        }

        float progress = 1f - ((targetTime - songTime) / approachTime);
        float currentY = Mathf.LerpUnclamped(spawnY, hitY, progress);

        Vector2 currentPos = rectTransform.anchoredPosition;
        currentPos.y = currentY;
        rectTransform.anchoredPosition = currentPos;
    }
}