using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float baseSpeed = 4f;          // speed with an empty backpack
    private float speedMultiplier = 1f;   // 1 = normal, 0.8 or 0.6 when heavy

    public float boostMultiplier = 1.5f;  // energy drink speed

    [Tooltip("Same value as the zombie's: one zombie and the player push equally hard, two zombies win")]
    public float pushStrength = 60f;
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
        Vector2 wanted = input * baseSpeed * speedMultiplier * boost;
        // Push towards the wanted speed with a limited force, so carts and zombies
        // push back. Free movement still feels instant (full speed in about 0.1 s).
        Vector2 force = (wanted - rb.linearVelocity) * rb.mass / Time.fixedDeltaTime;
        rb.AddForce(Vector2.ClampMagnitude(force, pushStrength));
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