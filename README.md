# My_Gesture_Libary
This is combination of Computer Vision and unity where i will showcase many applications of computer vision in the Game development sector and in future to use this to help people

## How it works

```
camera -> python/gesture_server.py -> UDP port 5052 -> GestureReceiver.cs in Unity -> the scene
                                   -> UDP port 5053 -> CameraFeed.cs (the camera picture)
```

Python recognises the hand gesture and sends its name, the index fingertip position, and the palm's angle and size, and the wrist position. It also sends the camera picture, only to this PC. Unity decides what the gesture does.

| Folder | What is in it |
|---|---|
| `python/` | `gesture_server.py` is the one to run. `my_signals.py` has the custom gestures: `Pinch`, `Three`, `Gun`, `Gun_Down` and `Claw` |
| `unity/` | The Unity project, with six scenes: Cube Follow, Basket Catch, Drawing, Shooting, Claw HUD and Wrist HUD |
| `journal/` | The story of the project: what I tried, what broke and what I learned. Read `THE_JOURNAL.md`, or open the folder as a vault in Obsidian and open `Journal Map` to see it as cards |

## Setup

You need Windows, a webcam, Python 3.11 and Unity 6000.3.6f1.

1. Install the Python packages:

   ```powershell
   cd python
   py -3.11 -m venv mp_env
   .\mp_env\Scripts\python.exe -m pip install -r requirements.txt
   ```

2. In Unity Hub, choose **Add project from disk** and pick the `unity` folder. The first open is slow, because Unity rebuilds its `Library` folder.

## Run

1. From the `python` folder, start the server. Press Esc in the camera window to stop it.

   ```powershell
   .\mp_env\Scripts\python.exe gesture_server.py
   ```

2. In Unity, open a scene from `Assets/Scenes` and press Play. The Console shows `Gesture: <name>` when it works.
