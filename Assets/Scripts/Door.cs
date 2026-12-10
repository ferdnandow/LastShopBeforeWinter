using UnityEngine;

// Sliding double door made from the door sprite.
// The sprite is cut in two leaves (top half and bottom half) that slide apart.
// Zombie door: opens for a moment every time a zombie comes in.
// Exit door: opens when the player gets close.
[RequireComponent(typeof(SpriteRenderer))]
public class Door : MonoBehaviour
{
    public float openDistance = 0.4f;     // how far each leaf slides
    public float speed = 2.5f;
    [Tooltip("Opens by itself when the player is this close. 0 = never (zombie door).")]
    public float openWhenPlayerNear = 0f;

    private Transform topLeaf, bottomLeaf;
    private float openTimer;
    private Transform player;

    void Start()
    {
        SpriteRenderer original = GetComponent<SpriteRenderer>();
        Sprite sprite = original.sprite;
        Rect r = sprite.rect;
        float half = r.height / 2f;

        topLeaf = MakeLeaf("Top Leaf", original,
            Sprite.Create(sprite.texture, new Rect(r.x, r.y + half, r.width, half), new Vector2(0.5f, 0f), sprite.pixelsPerUnit));
        bottomLeaf = MakeLeaf("Bottom Leaf", original,
            Sprite.Create(sprite.texture, new Rect(r.x, r.y, r.width, half), new Vector2(0.5f, 1f), sprite.pixelsPerUnit));
        original.enabled = false;

        if (GameManager.Instance != null && GameManager.Instance.backpack != null)
        {
            player = GameManager.Instance.backpack.transform;
        }
    }

    Transform MakeLeaf(string name, SpriteRenderer original, Sprite sprite)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = original.sharedMaterial;
        sr.sortingLayerID = original.sortingLayerID;
        sr.sortingOrder = original.sortingOrder;
        sr.color = original.color;
        return go.transform;
    }

    public void OpenFor(float seconds)
    {
        openTimer = Mathf.Max(openTimer, seconds);
    }

    void Update()
    {
        if (topLeaf == null) return;

        openTimer -= Time.deltaTime;
        bool open = openTimer > 0f;
        if (!open && openWhenPlayerNear > 0f && player != null)
        {
            open = Vector2.Distance(player.position, transform.position) <= openWhenPlayerNear;
        }

        float target = open ? openDistance : 0f;
        float y = Mathf.MoveTowards(topLeaf.localPosition.y, target, speed * Time.deltaTime);
        topLeaf.localPosition = new Vector3(0f, y, 0f);
        bottomLeaf.localPosition = new Vector3(0f, -y, 0f);
    }
}
