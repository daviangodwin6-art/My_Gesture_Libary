import time
import json, math, socket
import cv2
import mediapipe as mp
from mediapipe.tasks import python
from mediapipe.tasks.python import vision

# --- 1. Hand skeleton: which landmark connects to which ---
HAND_CONNECTIONS = [
    (0,1),(1,2),(2,3),(3,4),          # thumb
    (0,5),(5,6),(6,7),(7,8),          # index
    (9,10),(10,11),(11,12),           # middle
    (13,14),(14,15),(15,16),          # ring
    (0,17),(17,18),(18,19),(19,20),   # pinky
    (5,9),(9,13),(13,17),             # palm
]

# --- 2. Create the landmarker in VIDEO mode ---
options = vision.HandLandmarkerOptions(
    base_options=python.BaseOptions(model_asset_path="hand_landmarker.task"),
    running_mode=vision.RunningMode.VIDEO,
    num_hands=2,
    min_hand_detection_confidence=0.5,
    min_tracking_confidence=0.5,
)
landmarker = vision.HandLandmarker.create_from_options(options)

# --- 3. Open your phone camera ---
cap = cv2.VideoCapture(0, cv2.CAP_DSHOW)
prev_time = time.time()

while True:
    ok, frame = cap.read()
    if not ok:
        print("No frame from camera"); break

    frame = cv2.resize(frame, (640, 360))
    frame = cv2.flip(frame, 1)                 # mirror view; remove if it feels wrong
    h, w, _ = frame.shape

    # --- 4. Convert and run detection ---
    rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)          # OpenCV is BGR, MediaPipe wants RGB
    mp_image = mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb)
    timestamp_ms = int(time.monotonic() * 1000)           # must always increase
    result = landmarker.detect_for_video(mp_image, timestamp_ms)

    # --- 5. Draw each detected hand ---
    for i, hand in enumerate(result.hand_landmarks):
        # landmarks are 0–1 (normalized), so convert to pixels
        pts = [(int(lm.x * w), int(lm.y * h)) for lm in hand]

        for a, b in HAND_CONNECTIONS:
            cv2.line(frame, pts[a], pts[b], (255, 255, 255), 2)
        for p in pts:
            cv2.circle(frame, p, 4, (0, 255, 0), -1)

        cv2.circle(frame, pts[8], 9, (0, 0, 255), -1)      # index fingertip

        label = result.handedness[i][0].category_name      # "Left" / "Right"
        cv2.putText(frame, label, (pts[0][0], pts[0][1] + 25),
                    cv2.FONT_HERSHEY_SIMPLEX, 0.7, (255, 255, 0), 2)

    # --- 6. FPS counter ---
    now = time.time()
    fps = 1 / (now - prev_time); prev_time = now
    cv2.putText(frame, f"FPS: {fps:.0f}", (10, 30),
                cv2.FONT_HERSHEY_SIMPLEX, 0.8, (0, 255, 255), 2)

    cv2.imshow("Hand Landmarks", frame)
    if cv2.waitKey(1) & 0xFF == 27:   # Esc to quit
        break

cap.release()
landmarker.close()
cv2.destroyAllWindows()