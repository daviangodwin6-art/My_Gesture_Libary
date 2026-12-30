using UnityEngine;

public class CubeFollow : MonoBehaviour
{
    [Tooltip("How far in front of the camera the cube moves")]
    public float depth = 10f;

    [Tooltip("Higher = snappier, lower = smoother")]
    [Range(1f, 30f)] public float smoothing = 12f;

    [Tooltip("Tick if left/right movement feels reversed")]
    public bool mirrorX = false;

    [Tooltip("Only move during this gesture. Leave empty = any gesture")]
    public string moveOnlyWhen = "Pointing_Up";

    Camera cam;
    Vector3 target;

    void Start()
    {
        cam = Camera.main;
        target = transform.position;
    }

    void Update()
    {
        var m = GestureReceiver.Latest;

        // No hand in view, or Python stopped sending → freeze where we are
        // LastReceiveTime is briefly 0 for each packet: that means fresh, not stale
        float last = GestureReceiver.LastReceiveTime;
        bool stale = last != 0f && Time.time - last > 0.5f;
        if (!m.hand || stale) return;
        if (moveOnlyWhen != "" && m.gesture != moveOnlyWhen) return;

        // MediaPipe: (0,0) = top-left.  Unity viewport: (0,0) = bottom-left → flip y
        float vx = mirrorX ? 1f - m.x : m.x;
        float vy = 1f - m.y;

        // Viewport (0–1) → world position at a fixed distance from the camera
        target = cam.ViewportToWorldPoint(new Vector3(vx, vy, depth));

        // Smooth movement: move a fraction of the way each frame (frame-rate independent)
        transform.position = Vector3.Lerp(transform.position, target,
                                          1f - Mathf.Exp(-smoothing * Time.deltaTime));
    }
}