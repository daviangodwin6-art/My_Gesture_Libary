# The Journal

A logbook of my hand gesture project: what happened, what the solution was, and whether it worked.
Oldest entry first. How the system works today is in `README.md`, one folder up; this file is how it got there.

## Where things stand (31 December 2026)

| Part | State |
|---|---|
| Camera -> Python -> Unity | Works |
| `Pinch`, `Three` | In use. A closed hand can still read as `Pinch` sometimes |
| Drawing scene | Double tap turns the pen on/off, the index finger draws, holding `Three` clears |
| `Gun` and shoot | Works as a trigger, not for precise aiming. Finished for now |
| Claw and Claw HUD scene | Works live (entry 9) |
| Camera picture in Unity, wrist HUD | Works live (entry 10). The ring can look off-centre on the hand |
| Gameplay | Ideas only. Next: ring offset, then the energy blast (see What's next) |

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
| 10 | Who works out the claw? | Python finds the claw, angle and palm size. Unity decides about the HUD, pull back and push | The same claw can then mean something else in another game |
| 11 | The 2D curl mixed up a tilted claw and a fist | Measure the curl in 3D | Tilting the hand hardly changes it |
| 12 | Unity can't open a camera Python is using | Python sends the picture too | The picture and the hand come from the same frame, so the HUD stays on the wrist |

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

The newer plan is in entry 9.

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

### 9. The claw: HUD and energy blast (31 December) - works live

This replaces the plan in entry 4. One gesture, the claw (like holding a ball), starts both.

```
Claw, palm to screen, held 0.3 s -> HUD opens
   |- twist like a dial -> fist -> picks that option (no twist = close, pick nothing)
   |- pull back -> HUD closes, blast is held
         |- fast push -> FIRE
         |- open hand, or slow push -> cancel
```

**How each part should work**

| Part | Plan | Why |
|---|---|---|
| Claw | How far each fingertip sits above its knuckle, divided by palm length | `finger_curl` fails when a fist faces the camera |
| Opening the HUD | Hold the claw for about 0.3 s | A relaxed hand looks like a claw |
| Twist (my idea) | Angle of the knuckle line (points 5 to 17), compared with its angle when the HUD opened | The knuckles stay steady while the fist closes |
| Left and right HUDs (my idea) | Each hand gets options on one side only | A right hand hardly turns to the left without the elbow |
| Picking | Lock the option from just before the fist closes | Closing the hand can move the dial |
| Pull back | Palm length **and** width must both shrink | A tilt shrinks only one of them |

**The curl measure on a simulated hand:** open 0.98, relaxed 0.84, light claw 0.70, claw 0.40, fist -0.33. These are not from a real hand, so the clip decides the limits.

**Rules to avoid clashes**
- While the HUD is open, ignore everything except a fist and an open hand. A twisting claw can read as `Gun_Down`, and a closing fist as `Pinch`.
- The fist check must run before `Pinch`.
- After it closes, the HUD can't reopen until the hand has fully opened or left the picture.
- The claw only *starts* the sequence. After that, a flickering claw must not end it.
- Use a small gap between options, such as entering at 35 degrees but leaving at 30.
- Hand lost or Python stopped for about 0.3 s: close the HUD and pick nothing.

**The message:** add `angle` and `side` (left or right hand), in `gesture_server.py` and `GestureReceiver.cs` together. `size` can wait for the blast. A name like `Claw` can't say how far the hand has twisted.

**Order:** record a clip -> claw check in `my_signals.py` -> message -> HUD timing in `GestureEvents.cs` -> new test scene -> blast. Start with one option per side, then add the second (four in total).

**Known risks**
- A relaxed hand tilted 30 degrees forward scored 0.55, between a light claw and a claw.
- MediaPipe may not track fingertips well when they point at the lens.
- MediaPipe may mix up left and right, because the picture is mirrored. Lock the side when the HUD opens.

**Tested on a real clip (31 December, right hand, one recording).** Where this differs from the plan above, this wins.

| Pose | 2D curl (the plan) | 3D curl (better) |
|---|---|---|
| Open palm | 0.80 to 1.25 | 1.81 to 1.91 |
| Relaxed, palm to screen | 0.31 to 0.37 | 1.63 to 1.68 |
| Claw, held still | 0.02 to 0.07 | 1.44 to 1.47 |
| Claw, tilted forward and back | **-0.57 to 1.35** | 1.25 to 1.66 |
| Claw, twisted | -0.10 to 0.67 | 1.49 to 1.94 |
| Fist, facing the camera | -0.96 to -0.35 | 0.68 to 0.82 |

- **3D curl:** wrist-to-fingertip distance divided by wrist-to-knuckle distance, averaged over the four fingers, using MediaPipe's `hand_world_landmarks`. The 2D version mixes up a tilted claw and a fist. `detect(pts)` only got 2D points, so the 3D ones are now passed in too.
- **Starting limits:** claw 1.35 to 1.6 to open the HUD, fist below 1.0. A relaxed hand is only just outside (1.63), so this is the thinnest margin.
- **Twist works,** with the forearm upright and pointing at the screen. It turned over 100 degrees outward but only about 25 to 35 inward, so one-sided HUDs are right. The angle moved by about 10 degrees or less while a fist closed.
- **Pull and push work.** Size = the larger of palm length and palm width. A pull shrank it to about 55-60%. In 0.3 s, a fast push grew it 2.5 to 3.3 times and a slow one at most 1.3. Limits to start with: held below 0.65, fire above 1.4.
- **Opening the hand during the push still fires.**

**Rules the clip changed**
- A dropping hand can look like a fist, so a fist only counts with the palm facing the camera.
- The HUD can open again after an open hand, a lost hand **or a palm turned away**. Without the last one it stayed locked.
- An open hand must **not** close the HUD: a far twist reads as open. Close it with an untwisted fist or by dropping the hand.
- While the HUD was in use, `Pinch` and `Gun_Down` did appear, so ignoring them is needed.
- MediaPipe calls my right hand `Left` in the server's mirrored picture, so the label must be swapped.

**Not tested yet:** the left hand, and other lighting or distances. The limits were chosen on the same clip they were checked on.

**Built (31 December): who does what**

My decision: Python works out the claw and sends numbers. Unity decides what they mean.

```
my_signals.py: Claw, Closed_Fist, palm angle, palm size    (Python: what is the hand doing?)
UDP: gesture, x, y, hand, angle, size
GestureEvents.cs: Open -> Pick / Close, or Hold -> Fire / Cancel    (Unity: what does it mean?)
ClawHud.cs: which twist is which option    (the scene: what does it do?)
```

- **No `side` field yet.** `angle` counts outward as positive for both hands, so one HUD works for either. Add `side` when the left and right HUDs must differ.
- **`size` is 0 when no palm faces the camera,** so Unity needs no extra field for "hand turned away".
- **The option is not locked early.** The angle moved by about 10 degrees or less while the fist closed, so wide options are enough.
- **A held blast waits** until I push, open my hand or take it away.
- **Claw limits used:** every finger above 1.2 and the average below 1.6. A fist needs every finger below 1.0.
- **Worked?** On the recorded clip, yes: right picks for all three fists (I had to pretend the hand opened between them, as the rules require), both fast pushes fired and the slow one cancelled. On the old gun clip, the shot count stayed at 9.
- **Live, same day:** the claw opened (`Open`), stayed open for about 30 s of twisting while the name flickered between `Claw` and `None`, and closed (`Close`) when the hand left. Fist to pick and the blast were not tried live. Dropping the hand once gave a false `Hold`, but it ended in `Cancel`, so nothing fired.
- **Mistake to remember:** the first live try showed no claw because the server from the old `HandGesture game` folder was running.

**The HUD (31 December):** scene Claw HUD, script `ClawHud.cs`. A needle turns with my hand, and two options sit on the right.
- 0 to 30 degrees = nothing, 30 to 70 = Option 1, over 70 = Option 2. The highlight changes only 5 degrees past an edge, so it doesn't flicker.
- A fist picks what was **highlighted**, so a small shift while closing doesn't matter.
- **Worked?** On the clip played through real Unity: both options lit up while twisting, the far twist picked Option 2, the straight and inward fists picked nothing, and the blast fired twice and cancelled once. My clip has no fist at Option 1, so the clip did not test that pick.
- **Live:** I played it and it worked perfectly.

### 10. Seeing myself in Unity, with a HUD on my wrist (31 December) - works live

- **My idea:** show the camera picture in Unity, with a HUD that follows my wrist point.
- **The look I chose:** extremely clean. Only a thin see-through ring on the wrist: no boxes, no skeleton, no instructions.

**How the picture gets to Unity**

```
gesture_server.py: camera frame -> small clean copy -> JPEG -> UDP 5053 -> CameraFeed.cs -> full-screen image
                                -> hand tracking    -> message -> UDP 5052 -> WristHud.cs -> ring on the wrist
```

- **Why Python sends it:** Windows often won't let two programs use one camera, and Python already has it.
- **Two new numbers in the message:** `wx` and `wy`, the wrist. While I twisted, the wrist moved the least of the points checked. The index fingertip moved over three times as far.

**How the picture was added, step by step**

1. **Python makes a clean copy** of each camera frame, before the skeleton is drawn on it. It is mirrored, so it feels like a mirror.
2. **Python squeezes it into a JPEG** and sends it to port 5053 (`send_picture` in `gesture_server.py`). One UDP message holds about 65,000 bytes, so a very detailed picture gets a lower quality.
3. **`CameraFeed.cs` catches it** on a background thread, so waiting for a picture never freezes the game. It keeps only the newest one, so a late picture is replaced and no delay builds up.
4. **`CameraFeed.cs` shows it** in `Update`: the JPEG becomes a texture on a RawImage. The AspectRatioFitter keeps its shape, so I don't look stretched.

**How the ring stays on my wrist** (`Follow` in `WristHud.cs`)

1. The Ring is a **child of the camera picture**, so both use the same space.
2. `wx`, `wy` (0 to 1) are turned into a place on that picture. `y` is flipped, because Unity counts upwards.
3. `size` sets the ring's size, so it shrinks when my hand moves away.
4. The picture is sent just before its message, so the ring is drawn for the same moment I see.

**What I lose by compressing (measured on my clip)**

| Size | Per picture | Unity needs | Looks |
|---|---|---|---|
| 640 x 360 | 28 KB | 5 ms | Slightly soft |
| **960 x 540 (chosen)** | 50 KB | 8 ms | Close to the original |
| 1280 x 720 | 64 KB | 11 ms | Almost the same, but at the limit of one UDP message |

- The compression hardly shows. Making the picture smaller is what softens it.
- Tracking still uses the uncompressed frame, so gestures are not affected.
- The camera itself gives 1280 x 720.

**The wrist HUD** (scene Wrist HUD, script `WristHud.cs`)
- The ring fades in when the claw opens. It follows the wrist and grows and shrinks with the palm.
- A dot slides round the ring as I twist. Two faint arcs are the options: the lit one turns bright and shows its name.
- A fist picks the lit arc, which stays bright while the ring fades out.
- Small moves are smoothed, because they are mostly tracking shake. Big moves are followed at once, so the ring doesn't lag.
- The options use the same angles as Claw HUD: under 30 degrees nothing, 30 to 70 Option 1, then Option 2.

**Worked?** On the clip, through the real server and real Unity: yes. The ring stayed on the wrist, both arcs lit up, a turned fist picked Option 2, and Unity ran at 54 to 61 frames per second in an almost empty scene.

**Live, same day:** I tried the scene and it works well.

**Problem I noticed live:** the ring can look off. It is centred on the wrist point, and that point isn't always in the middle of what I see. Not fixed yet: the plan is in What's next.

**Limits**
- The blast steps still work, but this scene shows nothing for them yet: the ring only fades out.
- The video can't be smoother than the camera. It was about 14 frames per second while I was screen recording.
- The arcs are always on the right, which suits my right hand.

**Gameplay ideas (nothing built)**
- **Blast Defence (favourite so far):** drones fly at me over my own video. The dial picks the blast, pulling back charges it, pushing fires.
- **Shield or blast:** one option is a shield on the wrist, the other is the blast.
- **Spell caster:** the game asks for a sequence of gestures.
- **Control panel:** the dial changes music, lights or slides.
- **No precise aiming,** because of what shooting taught me (entry 8). The blast would be a shockwave that grows from the hand, bigger after a longer charge.
- **What I chose to do first:** see What's next.

---

## What's next

Nothing here is built yet. In this order:

1. **Fix the ring's position.** Give it an offset from the wrist point, and test it live until it looks right.
   - Measure the offset in **palm sizes**, not pixels, so it still fits when my hand is near or far.
   - Try it with a tilted hand too: an offset that only goes straight up would slide off the hand.
   - It belongs in `Follow` in `WristHud.cs`, as a number I can change in the Inspector.
2. **The energy blast.** Pull back, push and cancel already work as events (`Hold`, `Fire`, `Cancel`). What is missing is something to see: a glow while it charges and a shockwave when it fires.
3. **Shield.** Make a pick on the dial do something: one option is the shield, the other is the blast.
4. **Enemies to blast.** They come at me over my own video. The shield blocks them and the blast destroys them. Score and lives come after that.

---

## Still open

- **False `Pinch` while shooting:** a dropping thumb comes close to the index finger, and `Pinch` is checked first, so it wins. It pauses the crosshair, and two close together could count as a double tap. Idea, not built: ignore `Pinch` until the hand leaves the gun pose.
- **False `Pinch` from a closed hand:** see entry 6.
- **Pointing straight into the lens** still flickers, because the camera cannot see the index finger well.
- **Fast swings or upward flicks** can fire a false shot.
- **The fingertip jumps** when seen from the front. The index knuckle (point 5) was steadier. Idea, not built: aim with the knuckle.
- **Claw and wrist HUD:** the left hand is untested, and the arcs would be on the wrong side for it.
- **Blast:** dropping the hand can give a false `Hold` (entry 9).

If I come back to shooting: fix the false `Pinch` first, then try aiming with the knuckle.

## What I learned

1. **Compare the hand with itself, not with the screen.** This solved the finger check, the pinch and the gun.
2. **Detect a movement as a movement,** not as two fixed positions.
3. **Python says what the hand is doing. Unity decides what it means.**
4. **Look at what I already have** before adding a file.
5. **Measure before choosing.** The clip showed that the 2D curl was wrong and that the picture costs little.
6. **Every fix has a cost.** Less smoothing is faster but shakier; catching fast shots brought more false ones.

What helped me find problems:

1. **Recordings.** A clip shows what really happened. Clips from the Camera app are best, because nothing is drawn over the hand.
2. **Replaying the same clip** through the old and new rules, so the comparison is fair.
3. **Testing the poses it should ignore** (thumbs-up, fist), not only the one it should find.
4. **Real hands over made-up ones.** The first gun passed on made-up hands and failed on the camera.
5. **Checking the whole chain.** Python looked right long before Unity had ever received a shot.
