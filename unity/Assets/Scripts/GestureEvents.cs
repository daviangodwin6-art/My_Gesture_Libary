using System;
using UnityEngine;

// Turns the continuous gesture stream into ONE-SHOT events.
// Any script can listen:  GestureEvents.OnGesture += MyMethod;
//                         GestureEvents.OnDoubleTap += MyMethod;
//                         GestureEvents.OnShoot += MyMethod;
public class GestureEvents : MonoBehaviour
{
    public static event Action<string> OnGesture;   // fires once per held gesture
    public static event Action OnDoubleTap;         // fires once per two quick pinches
    public static event Action OnShoot;             // fires once per thumb drop while aiming a Gun

    [Tooltip("Gesture must be held this long before it fires")]
    public float holdTime = 0.1f;

    [Tooltip("Longest time in seconds between the starts of the two pinches")]
    [Range(0.3f, 2f)] public float doubleTapTime = 0.8f;

    [Tooltip("Longest time in seconds the thumb may take to drop")]
    [Range(0.1f, 1f)] public float shootTime = 0.5f;

    string current = "None";
    float since;
    bool fired;

    bool wasPinch;
    float lastPinch = float.NegativeInfinity;   // when the last pinch started
    float lastGun = float.NegativeInfinity;     // when Gun was last seen

    void Update()
    {
        var m = GestureReceiver.Latest;

        // Uses the gesture alone, not m.hand, so a tracking dropout isn't counted as a second pinch
        CheckDoubleTap(m.gesture == "Pinch");
        CheckShoot(m.gesture);

        string g = m.hand ? m.gesture : "None";

        if (g != current)            // new gesture → restart timer, allow one fire
        {
            current = g;
            since = Time.time;
            fired = false;
            return;
        }

        if (!fired && Time.time - since >= holdTime)
        {
            fired = true;
            OnGesture?.Invoke(g);
        }
    }

    // Thumb up (Gun), then dropped (Gun_Down) = one shot
    void CheckShoot(string g)
    {
        if (g == "Gun") lastGun = Time.time;
        else if (g == "Gun_Down" && Time.time - lastGun <= shootTime)
        {
            lastGun = float.NegativeInfinity;   // the thumb must come up again before the next shot
            Debug.Log("Shoot");
            OnShoot?.Invoke();
        }
    }

    // Two pinch starts close together = one double tap
    void CheckDoubleTap(bool pinch)
    {
        if (pinch && !wasPinch)
        {
            if (Time.time - lastPinch <= doubleTapTime)
            {
                lastPinch = float.NegativeInfinity;   // a third pinch starts a new double tap
                OnDoubleTap?.Invoke();
            }
            else lastPinch = Time.time;
        }
        wasPinch = pinch;
    }
}