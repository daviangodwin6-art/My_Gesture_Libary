using System;
using System.Collections.Generic;
using UnityEngine;

// Open: claw held, show the HUD.  Pick: fist, read GestureEvents.Twist.  Close: hand gone, nothing picked
// Hold: pulled back, blast held.  Fire: pushed fast.  Cancel: slow push, open hand or hand gone
public enum ClawEvent { Open, Pick, Close, Hold, Fire, Cancel }

// Turns the continuous gesture stream into ONE-SHOT events.
// Any script can listen:  GestureEvents.OnGesture += MyMethod;
//                         GestureEvents.OnDoubleTap += MyMethod;
//                         GestureEvents.OnShoot += MyMethod;
//                         GestureEvents.OnClaw += MyMethod;      (tick Use Claw first)
public class GestureEvents : MonoBehaviour
{
    public static event Action<string> OnGesture;   // fires once per held gesture
    public static event Action OnDoubleTap;         // fires once per two quick pinches
    public static event Action OnShoot;             // fires once per thumb drop while aiming a Gun
    public static event Action<ClawEvent> OnClaw;   // each step of the claw: HUD, pick, blast
    public static float Twist { get; private set; } // degrees turned since the claw opened, outward = positive

    [Tooltip("Gesture must be held this long before it fires")]
    public float holdTime = 0.1f;

    [Tooltip("Longest time in seconds between the starts of the two pinches")]
    [Range(0.3f, 2f)] public float doubleTapTime = 0.8f;

    [Tooltip("Longest time in seconds the thumb may take to drop")]
    [Range(0.1f, 1f)] public float shootTime = 0.5f;

    [Header("Claw")]
    [Tooltip("Tick in scenes that use the claw. Other gestures are ignored while the claw is open")]
    public bool useClaw;

    [Tooltip("Seconds the claw must be held to open, or the hand must be gone or open to end it")]
    public float clawHold = 0.3f;

    [Tooltip("Blast is held when the palm shrinks below this share of its starting size")]
    [Range(0.3f, 0.9f)] public float pullSize = 0.65f;

    [Tooltip("Fires when the palm grows this many times bigger within Push Time")]
    [Range(1.1f, 3f)] public float pushGrowth = 1.4f;
    public float pushTime = 0.3f;

    enum ClawState { Ready, Open, Holding, Done }   // Done = the hand must open or leave first
    ClawState claw;
    float startAngle, startSize;
    float notClaw, notOpen;         // when the hand was last NOT a claw / NOT open
    float lastPalm = float.NegativeInfinity;
    readonly Queue<Vector2> sizes = new Queue<Vector2>();   // (time, palm size) for the last Push Time

    string current = "None";
    float since;
    bool fired;

    bool wasPinch;
    float lastPinch = float.NegativeInfinity;   // when the last pinch started
    float lastGun = float.NegativeInfinity;     // when Gun was last seen

    void Update()
    {
        var m = GestureReceiver.Latest;

        if (useClaw && CheckClaw(m)) return;    // a closing or twisting claw can look like Pinch or Gun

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

    // Claw -> twist and fist = pick, or pull back and push = blast. True while the claw is in use
    bool CheckClaw(GestureMsg m)
    {
        float now = Time.time;

        // LastReceiveTime is briefly 0 for each packet: that means fresh, not stale
        float last = GestureReceiver.LastReceiveTime;
        bool stale = last != 0f && now - last > 0.5f;

        if (!m.hand || stale || m.size <= 0f)       // hand gone or turned away
        {
            if (now - lastPalm >= clawHold)
            {
                if (claw == ClawState.Open) Send(ClawEvent.Close, ClawState.Ready);
                else if (claw == ClawState.Holding) Send(ClawEvent.Cancel, ClawState.Ready);
                claw = ClawState.Ready;
                notClaw = now;
            }
            return claw == ClawState.Open || claw == ClawState.Holding;
        }
        lastPalm = now;
        if (m.gesture != "Claw") notClaw = now;
        if (m.gesture != "Open_Palm") notOpen = now;

        sizes.Enqueue(new Vector2(now, m.size));
        while (now - sizes.Peek().x > pushTime) sizes.Dequeue();

        switch (claw)
        {
            case ClawState.Ready:
                if (now - notClaw < clawHold) break;
                startAngle = m.angle;
                startSize = m.size;
                Twist = 0f;
                Send(ClawEvent.Open, ClawState.Open);
                break;

            case ClawState.Open:
                Twist = Mathf.DeltaAngle(startAngle, m.angle);
                if (m.gesture == "Closed_Fist") Send(ClawEvent.Pick, ClawState.Done);
                else if (m.size < startSize * pullSize) Send(ClawEvent.Hold, ClawState.Holding);
                break;

            case ClawState.Holding:
                float smallest = m.size;
                foreach (var s in sizes) smallest = Mathf.Min(smallest, s.y);

                if (m.size > smallest * pushGrowth) Send(ClawEvent.Fire, ClawState.Done);
                else if (m.size > startSize * 0.95f || now - notOpen >= clawHold)   // slow push, or open hand
                    Send(ClawEvent.Cancel, ClawState.Done);
                break;

            case ClawState.Done:
                if (m.gesture == "Open_Palm") claw = ClawState.Ready;
                break;
        }
        return claw == ClawState.Open || claw == ClawState.Holding;
    }

    void Send(ClawEvent e, ClawState next)
    {
        claw = next;
        Debug.Log($"Claw: {e}  twist: {Twist:F0}");
        OnClaw?.Invoke(e);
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