using UnityEngine;
using UnityEngine.UI;

// Shows a dial while the claw is open: twist to highlight an option, make a fist to pick it.
// Sits on the Canvas. Needs a GestureReceiver and a GestureEvents with Use Claw ticked in the scene.
public class ClawHud : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("Shown only while the claw is open. Must not be the object this script is on")]
    public GameObject dial;
    public RectTransform needle;
    [Tooltip("From the smallest twist to the largest. The object's name is shown when picked")]
    public Image[] options;
    public Text status;

    [Header("Twist in degrees")]
    [Tooltip("Less than this = no option, so a fist here closes the HUD")]
    public float firstAngle = 30f;
    [Tooltip("How wide each option is. The last one has no end")]
    public float optionAngle = 40f;
    [Tooltip("How far past an edge you must turn before the highlight changes. Stops flickering")]
    public float edgeGap = 5f;

    [Header("Colours")]
    public Color normalColor = new Color(0.25f, 0.3f, 0.4f);
    public Color selectedColor = new Color(0f, 0.75f, 0.9f);

    int selected = -1;              // -1 = nothing

    void OnEnable() { GestureEvents.OnClaw += OnClaw; }
    void OnDisable() { GestureEvents.OnClaw -= OnClaw; }

    void Start()
    {
        dial.SetActive(false);
        status.text = "Make a claw";
    }

    void Update()
    {
        if (!dial.activeSelf) return;

        float twist = GestureEvents.Twist;
        needle.localRotation = Quaternion.Euler(0f, 0f, -twist);    // minus: Unity turns the other way

        // Keep the current option until the twist is clearly inside another one
        Select(Choose(selected, twist, options.Length, firstAngle, optionAngle, edgeGap));
    }

    // Which option a twist points at, -1 = none. WristHud uses this too
    public static int Choose(int current, float twist, int count, float first, float width, float gap)
    {
        int At(float t) => t < first ? -1 : Mathf.Min((int)((t - first) / width), count - 1);
        return Mathf.Clamp(current, At(twist - gap), At(twist + gap));
    }

    void Select(int option)
    {
        selected = option;
        for (int i = 0; i < options.Length; i++)
            options[i].color = i == selected ? selectedColor : normalColor;
    }

    // Called by GestureEvents once per step of the claw
    void OnClaw(ClawEvent step)
    {
        dial.SetActive(step == ClawEvent.Open);
        switch (step)
        {
            case ClawEvent.Open:
                Select(-1);
                status.text = "Twist to choose, fist to pick";
                break;
            case ClawEvent.Pick:        // picks what was highlighted, even if the fist moved the dial a little
                status.text = selected < 0 ? "Nothing picked" : $"Picked: {options[selected].name}";
                break;
            case ClawEvent.Close: status.text = "Make a claw"; break;
            case ClawEvent.Hold: status.text = "Blast held: push!"; break;
            case ClawEvent.Fire: status.text = "FIRE!"; break;
            case ClawEvent.Cancel: status.text = "Blast cancelled"; break;
        }
    }
}
