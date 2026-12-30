using UnityEngine;

public class BasketController : MonoBehaviour
{
    [Header("Hand range → full screen")]
    [Tooltip("Hand x at this value = basket at left wall")]
    [Range(0f, 0.5f)] public float handMin = 0.2f;
    [Tooltip("Hand x at this value = basket at right wall")]
    [Range(0.5f, 1f)] public float handMax = 0.8f;

    [Header("Feel")]
    [Range(1f, 30f)] public float smoothing = 15f;
    public bool mirrorX = false;

    Camera cam;
    float halfBasket;

    void Start()
    {
        cam = Camera.main;
        halfBasket = GetComponent<SpriteRenderer>().bounds.extents.x;
    }

    void Update()
    {
        var m = GestureReceiver.Latest;
        // LastReceiveTime is briefly 0 for each packet: that means fresh, not stale
        float last = GestureReceiver.LastReceiveTime;
        bool stale = last != 0f && Time.time - last > 0.5f;
        if (!m.hand || stale) return;                 // no hand → basket stays put

        // 1. Hand x (0–1) → 0–1 across the usable range
        float x = mirrorX ? 1f - m.x : m.x;
        float t = Mathf.InverseLerp(handMin, handMax, x);   // auto-clamps to 0–1

        // 2. 0–1 → world x between the walls, keeping the whole basket on screen
        float halfScreen = cam.orthographicSize * cam.aspect;
        float minX = -halfScreen + halfBasket;
        float maxX = halfScreen - halfBasket;
        float targetX = Mathf.Lerp(minX, maxX, t);

        // 3. Smooth horizontal movement only (y and z never change)
        Vector3 p = transform.position;
        p.x = Mathf.Lerp(p.x, targetX, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
        transform.position = p;
    }
}