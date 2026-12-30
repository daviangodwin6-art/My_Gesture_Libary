# The Journal

A logbook of my hand gesture project: what happened, what the solution was, and whether it worked.
Oldest entry first. How the system works today is in `README.md`; this file is how it got there.

## Where things stand (28 December 2026)

| Part | State |
|---|---|
| Camera -> Python -> Unity | Works |
| `Pinch`, `Three` | In use. A closed hand can still read as `Pinch` sometimes |
| Drawing scene | Double tap turns the pen on/off, the index finger draws, holding `Three` clears |
| `Gun` and shoot | Works as a trigger, not for precise aiming. Finished for now |
| Energy blast | Planned, not built |

## Key decisions and turning points

| # | Turning point | What I decided | Why |
|---|---|---|---|
| 1 | One point alone says nothing | Compare points with each other | A tip's `y` says where it is, not what the finger is doing |
| 2 | The same pinch gives different distances | Divide by the size of the hand | Far from the camera, everything looks smaller |
| 3 | Pinch was being built into the drawing app | Keep gestures separate from what they do | So one pinch works in any scene |
| 4 | Too many server files | One file to run: `gesture_server.py`. Rules go in `my_signals.py` | It already had the camera, the 21 points and the socket |
| 5 | A new message field for every gesture | A gesture is a **name**, not a field | A new gesture then needs no change to the message or the receiver |
| 6 | The fist kept reading as a pinch | Ask a second question: is the index finger reaching out? | Close tips alone don't prove a pinch |
| 7 | The gun failed when pointing at the screen | Compare the hand with itself, not with the screen | It must work on a normal laptop camera |
| 8 | Fast shots were missed | Detect a movement, not two fixed positions | In fast shooting the thumb never comes fully up |
| 9 | I played the Shooting scene | Keep shoot as a trigger, drop precise aiming | The fingertip shakes, and the hand that aims also fires |

---

## Log

### 1. Setup: camera to Unity (November 2026)

- **What I did:** set up MediaPipe, drew the hand skeleton, showed the built-in gesture names, and sent them to Unity over UDP.
- **Worked?** Yes, all three.
- **Limit I hit:** the built-in model knows only seven gestures, so it can't name a "3". I needed my own.

### 2. Understanding the 21 points (26 December)

- **Problem:** I had the landmarks, but didn't understand what `hand[8].y` gives me or how to use it in code.
- **What cleared it up:** a drawing with sliders for moving the hand and curling the finger.
  - `y` is a place in the **whole camera picture**, from 0 to 1. It is not measured from my hand.
  - It is **upside down**: 0 is the top, 1 is the bottom.
- **My wrong guess:** the tip alone should tell me if the finger is up. It doesn't. A raised finger on a low hand and a curled finger on a high hand can have the same tip `y`.
- **Solution:** compare the tip with its own middle joint. The joint moves with the hand, so the check works anywhere in the picture.
- **Worked?** Yes, for an upright hand. This became `fingers_up`, and then `Three` (index, middle and ring up, pinky down).

**The recipe I took from this:** describe the hand shape, turn it into yes/no questions about the points, then combine the answers into a name.

### 3. The maths of a pinch (26 December)

I had no webcam that day, so I worked on the logic only.

| Try | Idea | Result |
|---|---|---|
| 1 | Average of the thumb tip and index tip | Failed. It gives the middle point, not how far apart they are |
| 2 | Is the index tip low, and is the thumb close? | Half right. "Close" is the real question; "low" fails on real pinches |
| 3 | Distance between the two tips, with a limit | Right idea, but the distance changes when the hand moves nearer or further |
| 4 | Distance divided by palm size (wrist to middle knuckle) | This one stayed. It is `pinch_ratio` |

- **Detail to remember:** it is a **maximum** distance: a pinch is *below* the limit.
- **Detail to remember:** use pixels, not the 0 to 1 values. The picture is wider than it is tall, so 0.1 sideways and 0.1 down are different lengths.

### 4. Energy blast (26 December) - planned, not built

- **Idea:** slightly curled fingers, pull back, then push to release.
- **What I learned:** it is a sequence, so one frame can't catch it. The code must remember the stage: `IDLE -> READY -> CHARGED -> FIRE`.
- **Plan:** use palm size for the pull and push (smaller = further away), and give the push a time limit.
- **Known risk:** tilting the hand also makes the palm look smaller.
- **Still to decide:** push towards the camera, or sideways? Sideways is easier.

### 5. Drawing, and making gestures reusable (27 December)

- **Goal:** draw in a new Unity scene.
- **First version from Claude:** `draw_server.py` and `HandDraw.cs`. The "clear" rule was inside Python and the receiving was inside the drawing script.
- **I stopped it:** I wanted the pinch to be reusable anywhere, with Unity deciding what it means.
- **Second version from Claude:** `hand_server.py` and `HandReceiver.cs`. Better split, but still a new server, when I already had one.
- **I stopped it again:** `gesture_server.py` already had the socket and JSON code.
- **Final structure:**
  - `my_signals.py` has the rules for each gesture.
  - `gesture_server.py` is the only file that opens the camera and sends.
  - A custom gesture replaces the built-in **name**, so the message never changes.
  - In Unity, every script reads the same `GestureReceiver`.
- **Worked?** Yes. `Gun` was added later without changing the message or the receiver.

### 6. The fist that kept pinching (27 December)

- **Problem:** `Pinch` took over `Closed_Fist` every time.
- **Why:** in a fist, the thumb and index tips are also close together. Custom names win over built-in ones, so `Closed_Fist` never got through.
- **Solution:** also check that the index finger reaches out past the knuckles (`index_reach`, `REACH_LIMIT`).
- **Worked?** Partly. On the real camera, a closed hand seen side-on, with the thumb over a curled index, can still read as `Pinch`.

### 7. Smoothing against speed (27-28 December)

- **Problem:** a gesture had to appear in 6 of the last 8 frames before it counted. That was too slow for a double tap (two quick pinches).
- **Solution:** 2 of the last 3 frames (`AGREE = 2`, `WINDOW = 3`).
- **The cost:** less steady, for every gesture.
- **Also changed:** the pen now turns on and off with a double tap, and the index finger draws. This was a personal choice, suggested by my dad. The double tap is timed in Unity's `GestureEvents.cs`, so every scene can use it.

### 8. The shooting gesture (28 December)

**Status: finished for now.** It works and can be reused, but it is not meant for precise aiming.

**My first idea:** thumb up, index finger as the crosshair, all index points at the same y level, and a flick to fire. Pose first, flick later.

| Part | First idea | Final version |
|---|---|---|
| Thumb up | Thumb tip above its middle point on the screen | How far the thumb sticks up **compared with the hand itself** (`thumb_rise`) |
| Index out | All index points at the same y | How straight the finger is (`finger_curl`), at any angle |
| Other fingers | Not checked | At least 2 of the other 3 must be folded |
| Trigger | A flick | The thumb drops, like a gun's hammer. The hand stays steadier than with a flick |
| Crosshair | Index fingertip | Index fingertip, but it freezes when the thumb drops |

How a shot travels:

```
my_signals.py: Gun -> Gun_Down      (Python: which pose is it?)
GestureEvents.cs: OnShoot, once     (Unity: Gun_Down within 0.5 s of Gun)
Crosshair.cs: did it hit anything?  (the game decides what a shot does)
```

**Problem 1: "same y level" fails while aiming**
- **Why:** aiming up or down tilts the finger, so its points stop being level exactly when I aim.
- **Solution:** check the shape of the hand, not its angle.

**Problem 2: it only worked side-on, not when pointing at the screen**
- **Found by:** my screen recording. Pointing at the screen read as `Gun` in only 0-9% of frames.
- **Why:** a finger pointing at the camera looks short, so the checks thought it was folded. Moving the camera was not an option, because this must work on a normal laptop.
- **Solution:** compare the finger and thumb with the hand itself (`finger_curl`, `thumb_rise`).
- **Worked?** Yes: 87-100% on a clean test clip. A thumbs-up, fist, open hand or victory sign was never read as `Gun`.

**Problem 3: fast and small thumb drops were missed**
- **Found by:** a second recording. Five quick shots in a row did not count.
- **Why:** the thumb had fixed "up" and "down" positions. In fast shooting it never came fully up, so the shot never reloaded.
- **Tried first:** only changing the limits. It still missed some of the fast shots.
- **Solution:** measure movement. A drop of `THUMB_SWING` from the thumb's highest recent point shoots, and the same rise reloads.
- **Worked?** Yes: 27 shots counted instead of 16 on the same recording, including all five fast ones. The cost: false shots on the clean clip went from 1 to 3.

**Problem 4: the aim moves when shooting**
- **Why:** dropping the thumb also shifts the fingertip, often by up to about 8% of the picture in the Unity log.
- **Solution:** the crosshair follows only `Gun` and freezes on `Gun_Down`.
- **Worked?** Mostly. It can still drift slightly just before the drop is recognised.

**Conclusion**
- One thumb drop gives one shot, all the way from camera to Unity. Worth keeping.
- After playing the Shooting scene, I decided precise aiming with it would not make good gameplay.
- **Good uses:** a trigger where exact aim does not matter, such as fire, confirm or next, or big and slow targets.

---

## Still open

- **False `Pinch` while shooting:** a dropping thumb comes close to the index finger, and `Pinch` is checked first, so it wins. It pauses the crosshair, and two close together could count as a double tap. Idea, not built: ignore `Pinch` until the hand leaves the gun pose.
- **False `Pinch` from a closed hand:** see entry 6.
- **Pointing straight into the lens** still flickers, because the camera cannot see the index finger well.
- **Fast swings or upward flicks** can fire a false shot.
- **The fingertip jumps** when seen from the front. The index knuckle (point 5) was steadier. Idea, not built: aim with the knuckle.
- **Energy blast:** see entry 4.

If I come back to shooting: fix the false `Pinch` first, then try aiming with the knuckle.

## What I learned

1. **Compare the hand with itself, not with the screen.** This solved the finger check, the pinch and the gun.
2. **Detect a movement as a movement,** not as two fixed positions.
3. **Python says what the hand is doing. Unity decides what it means.**
4. **Look at what I already have** before adding a file.
5. **Every fix has a cost.** Less smoothing is faster but shakier; catching fast shots brought more false ones.

What helped me find problems:

1. **Recordings.** A clip shows what really happened. Clips from the Camera app are best, because nothing is drawn over the hand.
2. **Replaying the same clip** through the old and new rules, so the comparison is fair.
3. **Testing the poses it should ignore** (thumbs-up, fist), not only the one it should find.
4. **Real hands over made-up ones.** The first gun passed on made-up hands and failed on the camera.
5. **Checking the whole chain.** Python looked right long before Unity had ever received a shot.
