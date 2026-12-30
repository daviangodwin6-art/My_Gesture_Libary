using UnityEngine;

public enum FallingType { Ball, Bomb }

[RequireComponent(typeof(Rigidbody2D))]
public class FallingObject : MonoBehaviour
{
    public FallingType type = FallingType.Ball;
    public float fallSpeed = 3f;          // units per second

    Rigidbody2D rb;
    float bottomY;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        bottomY = -Camera.main.orthographicSize - 1f;   // just below the screen
    }

    void FixedUpdate()
    {
        // Physics-friendly movement, so trigger detection is reliable
        rb.MovePosition(rb.position + Vector2.down * fallSpeed * Time.fixedDeltaTime);

        if (rb.position.y < bottomY)
            Destroy(gameObject);          // missed (the GameManager will count this later)
    }
}