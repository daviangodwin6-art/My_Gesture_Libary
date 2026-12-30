import cv2
cap = cv2.VideoCapture(0, cv2.CAP_MSMF)   # use the combo that printed WORKS
while True:
    ok, frame = cap.read()
    if not ok:
        print("no frame"); break
    cv2.imshow("phone cam", frame)
    if cv2.waitKey(1) & 0xFF == 27:  # Esc to quit
        break
cap.release(); cv2.destroyAllWindows()