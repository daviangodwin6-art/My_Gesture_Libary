using UnityEngine;
using UnityEngine.UI;

// Aim with Gun, drop the thumb to shoot. Keeps score and lives. Sits on the Crosshair.
// Needs a GestureReceiver and a GestureEvents in the scene.
public class Crosshair : MonoBehaviour
{
    public Spawner spawner;

    [Header("UI")]
    public Text scoreText;
    public Text livesText;
    public Text gameOverText;

    [Header("Hand range → full screen")]
    [Tooltip("Hand x or y at this value = left or top edge")]
    [Range(0f, 0.5f)] public float handMin = 0.2f;
    [Tooltip("Hand x or y at this value = right or bottom edge")]
    [Range(0.5f, 1f)] public float handMax = 0.8f;

    [Header("Feel")]
    [Tooltip("Higher = snappier, lower = smoother")]
    [Range(1f, 30f)] public float smoothing = 12f;
    [Tooltip("How close a shot must be to an object to hit it")]
    public float shotRadius = 0.4f;

    Camera cam;
    int score;
    int lives = 3;

    void OnEnable() { GestureEvents.OnShoot += Shoot; }
    void OnDisable() { GestureEvents.OnShoot -= Shoot; }

    void Start() { cam = Camera.main; }

    void Update()
    {
        var m = GestureReceiver.Latest;

        // LastReceiveTime is briefly 0 for each packet: that means fresh, not stale
        float last = GestureReceiver.LastReceiveTime;
        bool stale = last != 0f && Time.time - last > 0.5f;

        // Only Gun moves the crosshair: it freezes as the thumb drops, so the shot goes where you aimed
        if (!m.hand || stale || m.gesture != "Gun") return;

        // Hand range → viewport (flip y: Unity's 0 is the bottom)
        float x = Mathf.InverseLerp(handMin, handMax, m.x);
        float y = 1f - Mathf.InverseLerp(handMin, handMax, m.y);
        Vector3 target = cam.ViewportToWorldPoint(new Vector3(x, y, -cam.transform.position.z));

        transform.position = Vector3.Lerp(transform.position, target,
                                          1f - Mathf.Exp(-smoothing * Time.deltaTime));
    }

    // Called by GestureEvents once per thumb drop
    void Shoot()
    {
        if (lives == 0) return;           // game over

        Collider2D hit = Physics2D.OverlapCircle(transform.position, shotRadius);
        if (hit == null) return;          // missed

        var obj = hit.GetComponent<FallingObject>();
        if (obj == null) return;          // ignore anything that isn't a falling object

        if (obj.type == FallingType.Ball) score++;
        else lives--;
        Destroy(obj.gameObject);

        scoreText.text = $"Score: {score}";
        livesText.text = $"Lives: {lives}";

        if (lives == 0)
        {
            spawner.spawning = false;
            spawner.ClearAll();
            gameOverText.text = $"Game Over\nScore: {score}";
            gameOverText.gameObject.SetActive(true);
        }
    }
}
