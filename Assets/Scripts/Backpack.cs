using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Goes on the Player. Press E or Space to take the nearest item.
// (CA1 said E. Space was added after playtesting because it felt easier.)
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
    public int ItemsTaken { get; private set; }
    public int Lives { get; private set; }

    [Header("Extra life")]
    public float invincibleTime = 2f;
    public bool IsInvincible => invincibleTimer > 0f;
    private float invincibleTimer;
    private SpriteRenderer sr;
    public float SpeedPercent => SpeedForWeight(Weight) * 100f;

    // The HUD can listen to this to update the text
    public event Action OnChanged;

    private PlayerMovement movement;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        // Blink while invincible after losing a life
        if (invincibleTimer > 0f)
        {
            invincibleTimer -= Time.deltaTime;
            if (sr != null) sr.enabled = invincibleTimer <= 0f || Mathf.Repeat(invincibleTimer, 0.2f) > 0.1f;
        }

        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        if (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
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
            HudMessage.Show("Bag is too heavy for the " + item.itemName + "!", HudMessage.Bad);
            return;
        }

        float speedBefore = SpeedForWeight(Weight);
        Points += item.points;
        Weight += item.weight;
        ItemsTaken++;
        if (item.extraLives > 0)
        {
            Lives += item.extraLives;
        }

        movement.SetSpeedMultiplier(SpeedForWeight(Weight));
        if (item.speedBoostSeconds > 0f)
        {
            movement.Boost(item.speedBoostSeconds);
        }

        Noise.Make(item.noise, transform.position);
        GameAudio.PickUp(item.noise);

        Debug.Log("Took " + item.itemName + " | Points: " + Points + " | Weight: " + Weight + " kg");
        string msg = item.points > 0 ? "+" + item.points + " " + item.itemName : item.itemName + ": speed boost!";
        if (item.extraLives > 0) msg += "  +1 LIFE";
        HudMessage.Show(msg + "  (" + item.noise.ToString().ToLower() + " noise)", HudMessage.Good);

        // Floating feedback over the item, and a warning when the bag makes you slower
        WorldFx.Popup(item.transform.position, item.points > 0 ? "+" + item.points : "SPEED!", HudMessage.Good);
        float speedNow = SpeedForWeight(Weight);
        if (speedNow < speedBefore)
        {
            WorldFx.Popup(transform.position + Vector3.up * 0.8f, "HEAVY! SPEED " + Mathf.RoundToInt(speedNow * 100f) + "%",
                          new Color(1f, 0.6f, 0.3f), 34);
        }

        Destroy(item.gameObject);
        OnChanged?.Invoke();
    }

    // Called when a zombie touches the player. Returns true if a life saved them.
    public bool TryUseLife()
    {
        if (IsInvincible) return true;
        if (Lives <= 0) return false;

        Lives--;
        invincibleTimer = invincibleTime;
        HudMessage.Show("The medicine saved you! Run!", HudMessage.Gold);
        GameAudio.Play(Sfx.LifeLost);
        OnChanged?.Invoke();
        return true;
    }

    // Used by the HUD to show "E - pick up ..."
    public Item NearestItem()
    {
        return FindNearestItem();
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
