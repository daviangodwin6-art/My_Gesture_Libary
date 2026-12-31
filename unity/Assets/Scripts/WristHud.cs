using UnityEngine;
using UnityEngine.UI;

// A thin see-through ring that follows the wrist while the claw is open.
// Twist to light up an arc, make a fist to pick it. Sits on the Ring, which must be a child of the CameraFeed.
// Needs a GestureReceiver and a GestureEvents with Use Claw ticked in the scene.
public class WristHud : MonoBehaviour
{
    [Header("Parts")]
    public CanvasGroup group;
    [Tooltip("Turns with the hand. The dot is its child")]
    public RectTransform marker;
    [Tooltip("Filled ring images, from the smallest twist to the largest. The object's name is shown when lit")]
    public Image[] arcs;
    [Tooltip("Next to the Ring, not inside it, so it stays the same size")]
    public Text label;

    [Header("Look")]
    [Tooltip("Ring radius, in palm sizes")]
    public float radius = 1.15f;
    [Range(0f, 1f)] public float faint = 0.3f;
    [Range(0f, 1f)] public float lit = 0.95f;
    public float fadeTime = 0.15f;
    [Tooltip("Empty space between the arcs, in degrees")]
    public float arcSpace = 4f;

    [Header("Twist in degrees")]
    public float firstAngle = 30f;
    public float optionAngle = 40f;
    public float edgeGap = 5f;

    RectTransform ring, feed;
    int selected = -1;              // -1 = nothing
    bool open;

    void OnEnable() { GestureEvents.OnClaw += OnClaw; }
    void OnDisable() { GestureEvents.OnClaw -= OnClaw; }

    void Start()
    {
        ring = (RectTransform)transform;
        feed = (RectTransform)ring.parent;
        group.alpha = 0f;

        // The arcs place themselves, so changing the angles above moves them too
        for (int i = 0; i < arcs.Length; i++)
        {
            arcs[i].fillAmount = (optionAngle - arcSpace) / 360f;
            arcs[i].rectTransform.localRotation =
                Quaternion.Euler(0f, 0f, -(firstAngle + i * optionAngle + arcSpace / 2f));
        }
        Select(-1);
    }

    void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, open ? 1f : 0f, Time.deltaTime / fadeTime);
        label.color = new Color(1f, 1f, 1f, selected < 0 ? 0f : group.alpha);

        if (group.alpha > 0f) Follow(false);
        if (!open) return;          // a picked arc stays lit while it fades out

        float twist = GestureEvents.Twist;
        float end = firstAngle + arcs.Length * optionAngle;
        marker.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Clamp(twist, -firstAngle, end));
        Select(ClawHud.Choose(selected, twist, arcs.Length, firstAngle, optionAngle, edgeGap));
    }

    void Follow(bool jump)
    {
        var m = GestureReceiver.Latest;
        if (!m.hand || m.size <= 0f) return;            // stay put while the palm can't be seen

        Vector2 area = feed.rect.size;
        var target = new Vector2((m.wx - 0.5f) * area.x, (0.5f - m.wy) * area.y);       // flip y for Unity
        float scale = m.size * area.y * radius / (ring.rect.width / 2f);

        // Small moves are mostly tracking shake, so smooth them; follow big moves at once
        float distance = Vector2.Distance(ring.anchoredPosition, target) / area.y;
        float speed = Mathf.Lerp(10f, 60f, distance / 0.05f);
        float t = jump ? 1f : 1f - Mathf.Exp(-speed * Time.deltaTime);
        ring.anchoredPosition = Vector2.Lerp(ring.anchoredPosition, target, t);
        ring.localScale = Vector3.one * Mathf.Lerp(ring.localScale.x, scale, jump ? 1f : 1f - Mathf.Exp(-12f * Time.deltaTime));

        if (selected < 0) return;
        float angle = (firstAngle + (selected + 0.5f) * optionAngle) * Mathf.Deg2Rad;
        float reach = ring.rect.width / 2f * ring.localScale.x + 30f;
        Vector2 spot = ring.anchoredPosition + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * reach;
        spot.x = Mathf.Min(spot.x, area.x / 2f - label.preferredWidth - 20f);           // keep it on the screen
        label.rectTransform.anchoredPosition = spot;
    }

    void Select(int option)
    {
        selected = option;
        for (int i = 0; i < arcs.Length; i++)
            arcs[i].color = new Color(1f, 1f, 1f, i == selected ? lit : faint);
        if (selected >= 0) label.text = arcs[selected].name;
    }

    // Called by GestureEvents once per step of the claw
    void OnClaw(ClawEvent step)
    {
        open = step == ClawEvent.Open;
        if (open)
        {
            Select(-1);
            Follow(true);
        }
        else if (step != ClawEvent.Pick) Select(-1);    // only a pick stays lit
    }
}
