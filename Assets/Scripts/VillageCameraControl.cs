using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// Drive only the existing world-space Cinemachine follow rig.
// Dialogue, dance and rhythm have their own cameras.
internal sealed class VillageCameraControl
{
    const float MinPitch = 3f, MaxPitch = 74f;
    const float MinRange = 3.6f, MaxRange = 17f;
    readonly CinemachineFollow follow;
    readonly Transform player;
    readonly float homeYaw, homePitch, homeRange;
    readonly RaycastHit[] blockers = new RaycastHit[24];
    float yaw, pitch, targetYaw, targetPitch, range, targetRange, clearance;
    bool captured, oldVisible;
    CursorLockMode oldLock;

    public VillageCameraControl(Transform actor)
    {
        player = actor;
        foreach (var body in Object.FindObjectsByType<CinemachineFollow>(FindObjectsSortMode.None))
        {
            if (!body.TryGetComponent<CinemachineCamera>(out var cam) ||
                cam.Target.TrackingTarget != actor || body.name != "CM_PlayerFollow") continue;
            follow = body;
            var angles = body.transform.eulerAngles;
            targetYaw = yaw = homeYaw = angles.y;
            targetPitch = pitch = homePitch = angles.x;
            targetRange = range = clearance = homeRange = body.FollowOffset.magnitude;
            // Tighter tracking keeps the character in the frame while sprinting close up.
            body.TrackerSettings.PositionDamping = new Vector3(.26f, .48f, .26f);
            break;
        }
    }

    public void Release()
    {
        if (!captured) return;
        captured = false;
        Cursor.lockState = oldLock;
        Cursor.visible = oldVisible;
    }

    public Quaternion ReadView(bool allow, float dt)
    {
        if (!follow) return Quaternion.identity;
        var mouse = Mouse.current;
        if (!allow || !Application.isFocused || mouse == null)
        {
            Release();
            return Quaternion.Euler(0, yaw, 0);
        }

        bool down = mouse.rightButton.isPressed;
        if (captured && (!down || Cursor.lockState != CursorLockMode.Locked)) Release();
        if (mouse.middleButton.wasPressedThisFrame)
        {
            targetYaw = homeYaw;
            targetPitch = homePitch;
            targetRange = homeRange;
        }
        else
        {
            if (down && !captured && mouse.rightButton.wasPressedThisFrame)
            {
                oldVisible = Cursor.visible;
                oldLock = Cursor.lockState;
                captured = true;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else if (captured)
            {
                // Pointer delta is already integrated per frame, including at low frame rates.
                Vector2 delta = mouse.delta.ReadValue();
                targetYaw = Mathf.Repeat(targetYaw + delta.x * .18f, 360f);
                targetPitch = Mathf.Clamp(targetPitch - delta.y * .14f, MinPitch, MaxPitch);
            }
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 8f) wheel /= 120f;
            targetRange = Mathf.Clamp(targetRange * Mathf.Exp(-.13f * Mathf.Clamp(wheel,-6f,6f)), MinRange, MaxRange);
        }

        float ease = 1f - Mathf.Exp(-32f * dt);
        yaw = Mathf.LerpAngle(yaw, targetYaw, ease);
        pitch = Mathf.Lerp(pitch, targetPitch, ease);
        range = Mathf.Lerp(range, targetRange, 1f - Mathf.Exp(-14f * dt));
        return Quaternion.Euler(0, yaw, 0);
    }

    public void Place(float dt)
    {
        if (!follow) return;
        Quaternion look = Quaternion.Euler(pitch, yaw, 0);
        Vector3 back = look * Vector3.back;
        // Probe from chest height. Keep the original wide shot, lift the aim on close-ups.
        Vector3 pivot = Vector3.up * .98f;
        float lift = Mathf.Max(Mathf.InverseLerp(homeRange, MinRange, range), 1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,18,pitch)));
        Vector3 offset = back * range + pivot * lift;
        Vector3 ray = offset - pivot;
        float length = ray.magnitude;
        Vector3 axis = ray / length;
        float limit = length;
        int hits = Physics.SphereCastNonAlloc(player.position + pivot, .31f, axis, blockers,
            length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits; i++)
        {
            var hit = blockers[i];
            if (hit.transform.IsChildOf(player) || hit.distance < .01f) continue;
            limit = Mathf.Min(limit, Mathf.Max(1.05f, hit.distance - .08f));
        }
        // Pull in immediately at a wall. Ease back to the selected zoom once clear.
        clearance = Mathf.Min(limit, Mathf.Lerp(clearance, limit, 1f - Mathf.Exp(-6f * dt)));
        follow.FollowOffset = pivot + axis * clearance;
        follow.transform.rotation = look;
    }
}
