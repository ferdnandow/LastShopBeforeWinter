using UnityEngine;

// Plays a list of sprites in a loop (the frames from Piskel).
// Used on the items so they pulse and catch the player's eye.
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteAnimation : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 6f;   // same speed as in Piskel

    private SpriteRenderer sr;
    private float timer;
    private int index;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        // Start on a random frame so all items don't pulse at the same time
        if (frames != null && frames.Length > 0)
        {
            index = Random.Range(0, frames.Length);
            sr.sprite = frames[index];
        }
    }

    // Lets another script (Item) move the animation to a different renderer
    public void SetRenderer(SpriteRenderer renderer)
    {
        sr = renderer;
        if (frames != null && frames.Length > 0) sr.sprite = frames[index];
    }

    void Update()
    {
        if (frames == null || frames.Length < 2 || fps <= 0f) return;

        timer += Time.deltaTime;
        if (timer >= 1f / fps)
        {
            timer -= 1f / fps;
            index = (index + 1) % frames.Length;
            sr.sprite = frames[index];
        }
    }
}
