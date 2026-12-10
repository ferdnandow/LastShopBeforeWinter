using UnityEngine;

public enum Rarity { Common, Rare, VeryRare }

// Put this on every item in the shop. Values come from the CA1 item table.
[RequireComponent(typeof(Collider2D))]
public class Item : MonoBehaviour
{
    public string itemName = "Item";
    public int points = 10;
    public float weight = 0.5f;
    public NoiseLevel noise = NoiseLevel.Low;
    public Rarity rarity = Rarity.Common;

    [Tooltip("Only for the energy drink: seconds of extra speed. Leave 0 for normal items.")]
    public float speedBoostSeconds = 0f;

    [Tooltip("Only for medicine: extra lives it gives (after playtest: one hit was too punishing)")]
    public int extraLives = 0;

    [Tooltip("Glow around the item in the dark, coloured by rarity")]
    public bool glow = true;

    [Tooltip("Small floating motion so items stand out (works with or without frame animation)")]
    public float bobHeight = 0.06f;
    public float bobSpeed = 2.5f;

    private SpriteRenderer sr;
    private Transform visual;
    private float phase;

    void Start()
    {
        if (glow) GlowLight.AddRarityGlow(gameObject, rarity);

        // Move only the picture, not the collider: put the sprite on a child object
        SpriteRenderer original = GetComponent<SpriteRenderer>();
        if (original != null && bobHeight > 0f)
        {
            GameObject child = new GameObject("Visual");
            child.transform.SetParent(transform, false);
            sr = child.AddComponent<SpriteRenderer>();
            sr.sprite = original.sprite;
            sr.sharedMaterial = original.sharedMaterial;
            sr.sortingLayerID = original.sortingLayerID;
            sr.sortingOrder = original.sortingOrder;
            sr.color = original.color;
            original.enabled = false;
            visual = child.transform;

            // Frame animations now drive the child renderer
            SpriteAnimation anim = GetComponent<SpriteAnimation>();
            if (anim != null) anim.SetRenderer(sr);
        }
        phase = Random.value * 10f;
    }

    void Update()
    {
        if (visual == null) return;
        visual.localPosition = new Vector3(0f, Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight, 0f);
    }

    // Runs when the component is added in the editor: items are triggers,
    // so the player walks over them and only takes them by pressing E.
    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }
}
