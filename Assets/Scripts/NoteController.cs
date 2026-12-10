using UnityEngine;

public class NoteController : MonoBehaviour
{
    public float assignedBeat;
    private Vector3 spawnPos;
    private Vector3 hitPos;
    private float beatsShown;
    public bool wasHit = false;

    public void Init(float beat, Vector3 spawn, Vector3 hit, float advanceBeats)
    {
        assignedBeat = beat;
        spawnPos = spawn;
        hitPos = hit;
        beatsShown = advanceBeats;
    }

    void Update()
    {
        float progress = (beatsShown - (assignedBeat - Conductor.Instance.songPositionInBeats)) / beatsShown;
        transform.position = Vector3.LerpUnclamped(spawnPos, hitPos, progress);

        // Nốt trôi quá vạch mà chưa bấm -> MISS
        if (progress > 1.25f && !wasHit)
        {
            wasHit = true;
            Conductor.Instance.OnNoteMiss(this);
            Destroy(gameObject);
        }
    }
}