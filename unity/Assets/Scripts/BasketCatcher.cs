using UnityEngine;
using UnityEngine.UI;

// Detects what falls into the basket and keeps score and lives. Sits on the Basket.
public class BasketCatcher : MonoBehaviour
{
    public Spawner spawner;

    [Header("UI")]
    public Text scoreText;
    public Text livesText;
    public Text gameOverText;

    int score;
    int lives = 3;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (lives == 0) return;           // game over

        var obj = other.GetComponent<FallingObject>();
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
