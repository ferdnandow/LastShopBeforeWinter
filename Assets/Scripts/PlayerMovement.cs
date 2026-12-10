using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float baseSpeed = 4f;          // speed with an empty backpack
    private float speedMultiplier = 1f;   // 1 = normal, 0.8 or 0.6 when heavy

    public float boostMultiplier = 1.5f;  // energy drink speed
    private float boostTimer = 0f;

    private Rigidbody2D rb;
    private Vector2 input;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        
        Keyboard k = Keyboard.current;
        if (k == null) return;

        float x = 0f, y = 0f;
        if (k.aKey.isPressed) x -= 1f;
        if (k.dKey.isPressed) x += 1f;
        if (k.sKey.isPressed) y -= 1f;
        if (k.wKey.isPressed) y += 1f;

        
        input = new Vector2(x, y).normalized;

        if (boostTimer > 0f) boostTimer -= Time.deltaTime;
    }

    void FixedUpdate()
    {
       
        float boost = boostTimer > 0f ? boostMultiplier : 1f;
        rb.linearVelocity = input * baseSpeed * speedMultiplier * boost;
    }

   
    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = multiplier;
    }

    // Energy drink: faster for a few seconds
    public void Boost(float seconds)
    {
        boostTimer = seconds;
    }
}