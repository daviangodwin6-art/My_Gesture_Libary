import time
from pathlib import Path
from collections import deque, Counter
import cv2
import mediapipe as mp
from mediapipe.tasks import python
from mediapipe.tasks.python import vision
import json, socket
from my_signals import detect, toggle, off, KEYS

sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
UNITY_ADDR = ("127.0.0.1", 5052)

# ---------- settings to experiment with ----------
TEST_SECONDS = 0        # auto-stop after this many seconds (set 0 to run forever)
RESIZE = (640, 360)      # set to None to test full 1280x720
WINDOW = 3               # smoothing: look at last N frames
AGREE = 2                # smoothing: how many of them must agree
# --------------------------------------------------

MODEL_PATH = Path(__file__).parent / "gesture_recognizer.task"
HAND_CONNECTIONS = [
    (0,1),(1,2),(2,3),(3,4), (0,5),(5,6),(6,7),(7,8),
    (9,10),(10,11),(11,12), (13,14),(14,15),(15,16),
    (0,17),(17,18),(18,19),(19,20), (5,9),(9,13),(13,17),
]

options = vision.GestureRecognizerOptions(
    base_options=python.BaseOptions(model_asset_path=str(MODEL_PATH)),
    running_mode=vision.RunningMode.VIDEO,
    num_hands=1,                       # one hand for testing = cleaner stats
    min_hand_detection_confidence=0.5,
    min_tracking_confidence=0.5,
)
recognizer = vision.GestureRecognizer.create_from_options(options)
cap = cv2.VideoCapture(0, cv2.CAP_DSHOW)

stats = Counter()
history = deque(maxlen=WINDOW)
stable = "None"
frames, start = 0, time.time()
prev_time = start

while True:
    ok, frame = cap.read()
    if not ok:
        print("No frame from camera"); break
    if RESIZE:
        frame = cv2.resize(frame, RESIZE)
    frame = cv2.flip(frame, 1)
    h, w, _ = frame.shape

    rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
    mp_image = mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb)
    result = recognizer.recognize_for_video(mp_image, int(time.monotonic() * 1000))
    frames += 1

    if result.hand_landmarks:
        hand = result.hand_landmarks[0]
        pts = [(int(lm.x * w), int(lm.y * h)) for lm in hand]
        for a, b in HAND_CONNECTIONS:
            cv2.line(frame, pts[a], pts[b], (255, 255, 255), 2)
        for p in pts:
            cv2.circle(frame, p, 4, (0, 255, 0), -1)
        cv2.circle(frame, pts[8], 9, (0, 0, 255), -1)

        top = result.gestures[0][0]
        name, score = top.category_name, top.score
        custom = detect(pts)               # your gestures, from my_signals.py
        if custom:
            name, score = custom, 1.0
        stats[name] += 1
        history.append(name if score > 0.5 else "None")
        cv2.putText(frame, f"raw: {name} ({score:.2f})", (10, 60),
                    cv2.FONT_HERSHEY_SIMPLEX, 0.6, (0, 165, 255), 2)
    else:
        stats["NO_HAND"] += 1
        history.append("None")

    # ---- smoothing: only change when most recent frames agree ----
    best, count = Counter(history).most_common(1)[0]
    if count >= AGREE and best != stable:
        stable = best
        print(f"STABLE -> {stable}")
    cv2.putText(frame, f"STABLE: {stable}", (10, 95),
                cv2.FONT_HERSHEY_SIMPLEX, 0.9, (0, 255, 0), 2)
    tip_x, tip_y = (hand[8].x, hand[8].y) if result.hand_landmarks else (0.5, 0.5)
    msg = {"gesture": stable, "x": round(tip_x, 3), "y": round(tip_y, 3),
           "hand": bool(result.hand_landmarks)}
    sock.sendto(json.dumps(msg).encode(), UNITY_ADDR)

    now = time.time()
    fps = 1 / max(now - prev_time, 1e-6); prev_time = now
    cv2.putText(frame, f"FPS: {fps:.0f}", (10, 30),
                cv2.FONT_HERSHEY_SIMPLEX, 0.8, (0, 255, 255), 2)

    if off:
        letters = [key.upper() for key, names in KEYS.items() if names[0] in off]
        cv2.putText(frame, "OFF: " + ",".join(letters), (10, 120),
                    cv2.FONT_HERSHEY_SIMPLEX, 0.45, (0, 0, 255), 2)

    cv2.imshow("Gesture Recognizer", frame)
    key = cv2.waitKey(1) & 0xFF
    if key == 27:
        break
    toggle(chr(key))            # p, g or t; any other key does nothing
    if TEST_SECONDS and now - start > TEST_SECONDS:
        break

# ---------- summary (prints on Esc or timeout) ----------
elapsed = time.time() - start
cap.release(); recognizer.close(); cv2.destroyAllWindows()
print(f"\nAverage FPS: {frames / elapsed:.1f}  ({frames} frames in {elapsed:.1f}s)")
total = sum(stats.values())
for g, c in stats.most_common():
    print(f"{g:12} {c:5} frames  {100 * c / total:5.1f}%")