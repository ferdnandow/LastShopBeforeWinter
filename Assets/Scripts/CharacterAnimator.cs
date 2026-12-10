using UnityEngine;

// Shows the right sprite for the direction the character is walking:
// front (down), back (up), right, and left (or right flipped if no left frames).
// Each direction can have several frames for the walk cycle.
// If a list is empty the sprite is left alone.
[RequireComponent(typeof(SpriteRenderer))]
public class CharacterAnimator : MonoBehaviour
{
    public Sprite[] walkDown;    // facing the camera
    public Sprite[] walkUp;      // back to the camera
    public Sprite[] walkSide;    // facing right
    [Tooltip("Optional. If empty, walkSide is flipped for walking left.")]
    public Sprite[] walkLeft;
    public float fps = 6f;

    private SpriteRenderer sr;
    private Vector3 lastPos;
    private Sprite[] current;
    private float timer;
    private int frame;
    private bool flip;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        lastPos = transform.position;
        current = walkDown;
    }

    void LateUpdate()
    {
        Vector3 delta = transform.position - lastPos;
        lastPos = transform.position;
        bool moving = delta.sqrMagnitude > 0.000001f;

        if (moving)
        {
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                bool left = delta.x < 0f;
                bool hasLeft = walkLeft != null && walkLeft.Length > 0;
                current = left && hasLeft ? walkLeft : walkSide;
                flip = left && !hasLeft;
            }
            else
            {
                current = delta.y > 0f ? walkUp : walkDown;
                flip = false;
            }
        }

        if (current == null || current.Length == 0) return;

        if (moving)
        {
            timer += Time.deltaTime;
            if (timer >= 1f / fps)
            {
                timer -= 1f / fps;
                frame = (frame + 1) % current.Length;
            }
        }
        else
        {
            frame = 0;   // standing still: first frame
            timer = 0f;
        }

        sr.sprite = current[Mathf.Min(frame, current.Length - 1)];
        sr.flipX = flip;
    }
}
