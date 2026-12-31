import math

PINCH_LIMIT = 0.25      # lower = tips must be closer
REACH_LIMIT = 1.0       # index tip must be further from the wrist than the knuckles
INDEX_OUT_LIMIT = 1.5   # finger_curl above this = the index is out
FOLDED_LIMIT = 1.75     # finger_curl below this = the finger is folded
THUMB_SWING = 0.25      # how far thumb_rise must drop to shoot, and rise to reload; lower = smaller moves count
FIST_LIMIT = 1.0        # finger_reach of every finger below this = a fist
CLAW_MIN = 1.2          # finger_reach of every finger must be above this, so no finger is folded
CLAW_MAX = 1.6          # average finger_reach below this = a claw; a relaxed hand is about 1.65

# pts = the 21 hand landmarks in pixels, as (x, y)
# pts3d = the same 21 points in 3D, as (x, y, z); only the claw and the fist need them

def fingers_up(pts):
    # index, middle, ring, pinky: is the tip above the middle joint?
    return [pts[tip][1] < pts[tip - 2][1] for tip in (8, 12, 16, 20)]

def fingers_out(pts):
    # index, middle, ring, pinky: is the tip further from the wrist than the middle joint?
    # unlike fingers_up, this works when the hand is tilted or sideways
    return [math.dist(pts[0], pts[tip]) > math.dist(pts[0], pts[tip - 2]) for tip in (8, 12, 16, 20)]

def pinch_ratio(pts):
    tips = math.dist(pts[4], pts[8])    # thumb tip to index tip
    palm = math.dist(pts[0], pts[9])    # wrist to middle knuckle = hand size
    return tips / max(palm, 1)

def index_reach(pts):
    reach = math.dist(pts[0], pts[8])   # wrist to index tip
    palm = math.dist(pts[0], pts[9])    # wrist to middle knuckle = hand size
    return reach / max(palm, 1)

def is_pinch(pts):
    return pinch_ratio(pts) < PINCH_LIMIT and index_reach(pts) > REACH_LIMIT

def is_three(pts):
    return fingers_up(pts) == [True, True, True, False]

def finger_curl(pts, knuckle):
    # knuckle to tip, compared with knuckle to middle joint: about 2 = straight, 1 or less = curled
    # measured from the finger's own knuckle, so it also works when pointing at the camera
    straight = math.dist(pts[knuckle], pts[knuckle + 1])
    return math.dist(pts[knuckle], pts[knuckle + 3]) / max(straight, 1)

def thumb_rise(pts):
    # how far the thumb sticks up along the knuckle line (pinky to index), in hand widths
    # measured against the hand, not the screen, so tilting the aim doesn't change it
    line_x, line_y = pts[5][0] - pts[17][0], pts[5][1] - pts[17][1]
    thumb_x, thumb_y = pts[4][0] - pts[2][0], pts[4][1] - pts[2][1]
    return (thumb_x * line_x + thumb_y * line_y) / max(line_x ** 2 + line_y ** 2, 1)

def gun_grip(pts):
    # index out, other fingers folded, hand on its side; the thumb is checked separately
    on_side = pts[17][1] - pts[5][1] > abs(pts[17][0] - pts[5][0])      # an upright hand is Pointing_Up
    out = fingers_out(pts)
    folded = [finger_curl(pts, k) < FOLDED_LIMIT or not out[i] for i, k in ((1, 9), (2, 13), (3, 17))]
    # 2 of 3 is enough: from the front, one finger is often tracked badly
    return on_side and finger_curl(pts, 5) > INDEX_OUT_LIMIT and sum(folded) >= 2

# remembered between frames, because a shot is a movement, not a position
# mark = the thumb's highest point while it is up, or its lowest point while it is down
thumb = {"down": None, "mark": 0, "frames_lost": 0}

def is_gun_down(pts):
    if not gun_grip(pts):
        thumb["frames_lost"] += 1
        return False
    if thumb["frames_lost"] >= 3:       # a new grip: forget the old thumb position
        thumb["down"] = None
    thumb["frames_lost"] = 0

    rise = min(max(thumb_rise(pts), 0.1), 0.75)     # so one badly tracked frame can't move the mark too far
    if thumb["down"] is None:
        thumb["down"], thumb["mark"] = rise < 0.4, rise
    elif thumb["down"]:
        thumb["mark"] = min(thumb["mark"], rise)
        if rise > thumb["mark"] + THUMB_SWING:
            thumb["down"], thumb["mark"] = False, rise
    else:
        thumb["mark"] = max(thumb["mark"], rise)
        if rise < thumb["mark"] - THUMB_SWING:
            thumb["down"], thumb["mark"] = True, rise
    return thumb["down"]

def is_gun(pts):
    return gun_grip(pts) and not thumb["down"]      # is_gun_down has just updated thumb

def finger_reach(pts3d):
    # index, middle, ring, pinky: wrist to tip, compared with wrist to knuckle
    # about 0.7 = folded, 1.45 = claw, 1.85 = straight. In 3D, so tilting the hand hardly changes it
    return [math.dist(pts3d[0], pts3d[k + 3]) / max(math.dist(pts3d[0], pts3d[k]), 0.001) for k in (5, 9, 13, 17)]

def palm_facing(pts):
    # is the palm towards the camera? From the back, the index and pinky knuckles swap sides
    # pts must look like a right hand: gesture_server.py mirrors a left one first
    ax, ay = pts[5][0] - pts[0][0], pts[5][1] - pts[0][1]
    bx, by = pts[17][0] - pts[0][0], pts[17][1] - pts[0][1]
    return ax * by - ay * bx > 0

def palm_angle(pts):
    # tilt of the knuckle line (index to pinky) in degrees: about 0 = upright, more = turned outward
    return math.degrees(math.atan2(pts[17][1] - pts[5][1], pts[17][0] - pts[5][0]))

def palm_size(pts):
    # the larger of palm length and width: tilting shrinks only one, pulling back shrinks both
    return max(math.dist(pts[0], pts[9]), math.dist(pts[5], pts[17]))

def is_fist(pts, pts3d):
    return palm_facing(pts) and max(finger_reach(pts3d)) < FIST_LIMIT

def is_claw(pts, pts3d):
    reach = finger_reach(pts3d)
    return palm_facing(pts) and min(reach) > CLAW_MIN and sum(reach) / 4 < CLAW_MAX

# Gestures that need the 3D points. Checked before GESTURES, so a closing fist isn't a Pinch
GESTURES_3D = {
    "Closed_Fist": is_fist,     # the built-in name: the built-in check misses a turned fist
    "Claw": is_claw,
}

# Add a gesture: write a function above, then add one line here. First match wins.
GESTURES = {
    "Pinch": is_pinch,
    "Gun_Down": is_gun_down,    # must stay before Gun, which uses its result
    "Gun": is_gun,
    "Three": is_three,
}

# Press the key in the camera window to switch these gestures off or on
KEYS = {
    "p": ["Pinch"],
    "g": ["Gun", "Gun_Down"],   # a pair: shoot needs both
    "t": ["Three"],
}
off = set()                     # names that are switched off right now

def toggle(key):
    for name in KEYS.get(key, []):
        if name in off:
            off.remove(name)
        else:
            off.add(name)

def detect(pts, pts3d=None):
    if pts3d:
        for name, check in GESTURES_3D.items():
            if check(pts, pts3d):
                return name
    for name, check in GESTURES.items():
        # check runs even when off, so Gun_Down keeps its thumb memory up to date
        if check(pts) and name not in off:
            return name
    return None

if __name__ == "__main__":      # self-check: runs only when you run this file directly
    # made-up open hand: wrist at the bottom, thumb to the left, four fingers up
    palm = [(100, 200), (70, 180), (50, 160), (35, 145), (20, 130)]
    fingers = [(x, y) for x in (70, 90, 110, 130) for y in (100, 70, 50, 30)]
    open_hand = palm + fingers
    assert detect(open_hand) is None

    three = open_hand.copy()
    three[20] = (130, 110)      # pinky tip folded down
    assert detect(three) == "Three"

    pinch = open_hand.copy()
    pinch[4] = (72, 35)         # thumb tip touching index tip
    assert detect(pinch) == "Pinch"

    fist = open_hand.copy()
    fist[4], fist[8] = (80, 140), (72, 145)     # tips close, but folded in
    fist[12], fist[16], fist[20] = (90, 145), (110, 145), (130, 145)
    assert pinch_ratio(fist) < PINCH_LIMIT      # the old check alone would say Pinch
    assert detect(fist) is None

    # side view: index points left, thumb up, other three folded
    gun = [(200, 200), (180, 180), (155, 160), (150, 135), (148, 112),
           (120, 170), (90, 168), (70, 167), (50, 166),
           (118, 185), (95, 187), (105, 195), (120, 198),
           (120, 200), (100, 202), (110, 208), (122, 210),
           (125, 213), (108, 215), (115, 220), (127, 222)]
    assert detect(gun) == "Gun"

    gun_down = gun.copy()
    gun_down[3], gun_down[4] = (135, 150), (112, 158)       # thumb dropped onto the hand
    assert detect(gun_down) == "Gun_Down"

    thumbs_up = gun.copy()
    thumbs_up[6:9] = [(92, 172), (94, 186), (110, 190)]     # index loosely curled in
    assert detect(thumbs_up) is None

    # real hands recorded on the laptop camera, pointing at the screen
    front_gun = [(464, 227), (437, 177), (402, 131), (383, 91), (382, 55), (406, 155), (362, 152), (334,
           152), (322, 156), (401, 193), (336, 200), (315, 193), (319, 189), (398, 228),
           (336, 233), (315, 223), (317, 214), (398, 257), (345, 261), (323, 251), (319,
           239)]
    front_gun_down = [(387, 202), (362, 157), (334, 116), (306, 99), (286, 114), (335, 141), (293, 134), (262,
           135), (241, 136), (335, 176), (263, 183), (249, 184), (261, 181), (334, 209),
           (267, 213), (258, 209), (273, 200), (335, 236), (280, 240), (264, 230), (268,
           218)]
    front_thumbs_up = [(469, 234), (443, 183), (412, 141), (405, 102), (418, 65), (405, 175), (334, 183), (357,
           179), (384, 176), (410, 216), (335, 219), (356, 211), (382, 209), (415, 252),
           (344, 250), (364, 242), (390, 239), (419, 280), (366, 278), (380, 269), (401,
           267)]
    assert detect(front_gun) == "Gun"
    assert detect(front_gun_down) == "Gun_Down"
    assert detect(front_thumbs_up) is None

    def thumb_at(rise):         # front_gun with the thumb moved to an exact height
        hand = front_gun.copy()
        (x2, y2), (x5, y5), (x17, y17) = hand[2], hand[5], hand[17]
        hand[4] = (x2 + (x5 - x17) * rise, y2 + (y5 - y17) * rise)
        return hand
    # a wobble is ignored, a half drop shoots, a half rise reloads
    moves = [detect(thumb_at(rise)) for rise in (0.7, 0.55, 0.4, 0.05, 0.4, 0.1)]
    assert moves == ["Gun", "Gun", "Gun_Down", "Gun_Down", "Gun", "Gun_Down"]

    toggle("g")
    assert detect(front_gun) is None and detect(front_gun_down) is None     # off
    assert detect(three) == "Three"     # the others still work
    toggle("g")
    assert detect(front_gun) == "Gun"   # on again

    # made-up right hand in 3D, palm to the camera: every fingertip at the same reach
    def hand_at(*reach):
        knuckles = [(-3, -8), (-1, -9), (1, -9), (3, -8)]       # wrist at (0, 0)
        hand = [(0, 0, 0)] * 5
        for (x, y), r in zip(knuckles, reach):
            hand += [(x, y, 0)] * 3 + [(x * r, y * r, 0)]
        return hand
    front = [(100 + 10 * x, 200 + 10 * y) for x, y, _ in hand_at(1.45, 1.45, 1.45, 1.45)]
    back = [(200 - x, y) for x, y in front]
    assert palm_facing(front) and not palm_facing(back)
    assert detect(front, hand_at(1.45, 1.45, 1.45, 1.45)) == "Claw"
    assert detect(front, hand_at(0.7, 0.7, 0.7, 0.7)) == "Closed_Fist"
    assert detect(front, hand_at(1.65, 1.65, 1.65, 1.65)) != "Claw"     # relaxed
    assert detect(front, hand_at(1.9, 1.9, 0.8, 0.8)) != "Claw"         # one finger folded
    assert detect(back, hand_at(1.45, 1.45, 1.45, 1.45)) != "Claw"      # back of the hand
    assert detect(front_gun, hand_at(1.6, 0.9, 0.9, 0.9)) == "Gun"      # index out = not a fist

    def turned(degrees):        # front, turned like a dial
        c, s = math.cos(math.radians(degrees)), math.sin(math.radians(degrees))
        return [(x * c - y * s, x * s + y * c) for x, y in front]
    assert round(palm_angle(front)) == 0 and round(palm_angle(turned(90))) == 90
    assert math.isclose(palm_size(front), palm_size(turned(90)))        # twisting is not pulling back

    print("my_signals OK")
