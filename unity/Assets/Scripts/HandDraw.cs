using System.Collections.Generic;
using UnityEngine;

// Put this on the Pen sphere. Double tap (two quick pinches) turns the pen on/off, "Three" clears.
// Needs a GestureEvents in the scene.
public class HandDraw : MonoBehaviour
{
    [Tooltip("How far in front of the camera to draw")]
    public float depth = 10f;

    [Tooltip("Higher = snappier, lower = smoother")]
    [Range(1f, 30f)] public float smoothing = 15f;

    [Header("Line")]
    public float lineWidth = 0.1f;
    public Color lineColor = Color.cyan;
    [Tooltip("Skip points closer together than this")]
    public float minStep = 0.02f;

    Camera cam;
    Material lineMaterial;
    LineRenderer stroke;            // the line being drawn, null = pen lifted
    readonly List<LineRenderer> strokes = new List<LineRenderer>();

    bool penOn;

    void OnEnable()
    {
        GestureEvents.OnGesture += OnGesture;
        GestureEvents.OnDoubleTap += TogglePen;
    }

    void OnDisable()
    {
        GestureEvents.OnGesture -= OnGesture;
        GestureEvents.OnDoubleTap -= TogglePen;
    }

    void Start()
    {
        cam = Camera.main;
        lineMaterial = new Material(Shader.Find("Sprites/Default"));
    }

    void Update()
    {
        var m = GestureReceiver.Latest;

        // LastReceiveTime is briefly 0 for each packet: that means fresh, not stale
        float last = GestureReceiver.LastReceiveTime;
        bool stale = last != 0f && Time.time - last > 0.5f;
        if (!m.hand || stale)
        {
            stroke = null;
            return;
        }

        // Move the pen to the fingertip (flip y: Unity's 0 is the bottom)
        Vector3 target = cam.ViewportToWorldPoint(new Vector3(m.x, 1f - m.y, depth));
        transform.position = Vector3.Lerp(transform.position, target,
                                          1f - Mathf.Exp(-smoothing * Time.deltaTime));

        if (!penOn)
        {
            stroke = null;          // pen off: the next double tap starts a new line
            return;
        }

        if (stroke == null) stroke = NewStroke();
        AddPoint(transform.position);
    }

    void TogglePen() { penOn = !penOn; }

    // Called once by GestureEvents when a gesture has been held long enough
    void OnGesture(string g)
    {
        if (g == "Three") Clear();
    }

    LineRenderer NewStroke()
    {
        var line = new GameObject("Stroke").AddComponent<LineRenderer>();
        line.sharedMaterial = lineMaterial;
        line.startColor = line.endColor = lineColor;
        line.startWidth = line.endWidth = lineWidth;
        line.numCapVertices = line.numCornerVertices = 4;   // rounded ends and corners
        line.positionCount = 0;
        strokes.Add(line);
        return line;
    }

    void AddPoint(Vector3 pos)
    {
        int n = stroke.positionCount;
        if (n > 0 && Vector3.Distance(stroke.GetPosition(n - 1), pos) < minStep) return;
        stroke.positionCount = n + 1;
        stroke.SetPosition(n, pos);
    }

    void Clear()
    {
        foreach (var line in strokes) Destroy(line.gameObject);
        strokes.Clear();
        stroke = null;
    }
}