using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Goes on the Player. Press E to take the nearest item.
// Adds points and weight, slows the player down and makes noise.
[RequireComponent(typeof(PlayerMovement))]
public class Backpack : MonoBehaviour
{
    [Header("Backpack")]
    public float maxWeight = 15f;
    public float pickupRadius = 0.8f;

    [Header("Speed by weight (CA1 values)")]
    public float normalUpTo = 5f;      // 0 to 5 kg: 100%
    public float slowUpTo = 10f;       // 5 to 10 kg: 80%
    public float slowMultiplier = 0.8f;
    public float verySlowMultiplier = 0.6f; // above 10 kg

    public int Points { get; private set; }
    public float Weight { get; private set; }

    // The HUD can listen to this to update the text
    public event Action OnChanged;

    private PlayerMovement movement;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
    }

    void Update()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        if (k.eKey.wasPressedThisFrame)
        {
            TryPickUp();
        }
    }

    void TryPickUp()
    {
        Item item = FindNearestItem();
        if (item == null) return;

        if (Weight + item.weight > maxWeight)
        {
            Debug.Log("Backpack is full, can't take " + item.itemName);
            return;
        }

        Points += item.points;
        Weight += item.weight;

        movement.SetSpeedMultiplier(SpeedForWeight(Weight));
        if (item.speedBoostSeconds > 0f)
        {
            movement.Boost(item.speedBoostSeconds);
        }

        Noise.Make(item.noise);

        Debug.Log("Took " + item.itemName + " | Points: " + Points + " | Weight: " + Weight + " kg");

        Destroy(item.gameObject);
        OnChanged?.Invoke();
    }

    Item FindNearestItem()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, pickupRadius);

        Item nearest = null;
        float bestDistance = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            Item item = hit.GetComponent<Item>();
            if (item == null) continue;

            float d = Vector2.Distance(transform.position, item.transform.position);
            if (d < bestDistance)
            {
                bestDistance = d;
                nearest = item;
            }
        }
        return nearest;
    }

    float SpeedForWeight(float w)
    {
        if (w <= normalUpTo) return 1f;
        if (w <= slowUpTo) return slowMultiplier;
        return verySlowMultiplier;
    }

    // Shows the pickup range in the Scene view when the Player is selected
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, pickupRadius);
    }
}
