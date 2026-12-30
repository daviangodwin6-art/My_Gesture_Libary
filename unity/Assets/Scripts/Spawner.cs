using UnityEngine;

public class Spawner : MonoBehaviour
{
    [Header("Prefabs")]
    public FallingObject ballPrefab;
    public FallingObject bombPrefab;

    [Header("Spawning (GameManager will change these per level)")]
    public bool spawning = true;
    public float spawnInterval = 1.2f;          // seconds between spawns
    [Range(0f, 1f)] public float bombChance = 0.2f;
    public float fallSpeed = 3f;

    [Header("Area")]
    [Tooltip("Keep spawns this far from the side walls")]
    public float sideMargin = 0.8f;

    float timer;
    Camera cam;

    void Start() => cam = Camera.main;

    void Update()
    {
        if (!spawning) return;

        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            timer = 0f;
            Spawn();
        }
    }

    void Spawn()
    {
        // Pick ball or bomb
        FallingObject prefab = Random.value < bombChance ? bombPrefab : ballPrefab;

        // Random x across the screen, just above the top edge
        float halfWidth = cam.orthographicSize * cam.aspect;
        float x = Random.Range(-halfWidth + sideMargin, halfWidth - sideMargin);
        float y = cam.orthographicSize + 1f;

        FallingObject obj = Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity);
        obj.fallSpeed = fallSpeed;
    }

    // Used later by the GameManager on game over / restart
    public void ClearAll()
    {
        foreach (var obj in FindObjectsByType<FallingObject>(FindObjectsSortMode.None))
            Destroy(obj.gameObject);
    }
}