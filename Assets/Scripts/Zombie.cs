using UnityEngine;

// Follows the player through the aisles using GridMap.
// One touch and the game is over.
[RequireComponent(typeof(Rigidbody2D))]
public class Zombie : MonoBehaviour
{
    [Tooltip("Player base speed is 4. At 60% (heavy backpack) the player is 2.4, slower than this.")]
    public float speed = 2.8f;

    private Rigidbody2D rb;
    private SpriteRenderer sr;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    void FixedUpdate()
    {
        GridMap map = GridMap.Instance;
        if (map == null || map.target == null) return;

        // Same tile as the player: go straight at them. Otherwise follow the path.
        Vector3 goal = map.SameCellAsTarget(transform.position)
            ? map.target.position
            : map.NextStep(transform.position);

        Vector2 newPos = Vector2.MoveTowards(rb.position, goal, speed * Time.fixedDeltaTime);
        if (sr != null && Mathf.Abs(newPos.x - rb.position.x) > 0.001f)
        {
            sr.flipX = newPos.x < rb.position.x;
        }
        rb.MovePosition(newPos);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<Backpack>() != null && GameManager.Instance != null)
        {
            GameManager.Instance.Lose("A zombie got you!");
        }
    }
}
