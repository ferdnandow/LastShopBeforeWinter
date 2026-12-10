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

    [Tooltip("Glow around the item in the dark, coloured by rarity")]
    public bool glow = true;

    void Start()
    {
        if (glow) GlowLight.AddRarityGlow(gameObject, rarity);
    }

    // Runs when the component is added in the editor: items are triggers,
    // so the player walks over them and only takes them by pressing E.
    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }
}
