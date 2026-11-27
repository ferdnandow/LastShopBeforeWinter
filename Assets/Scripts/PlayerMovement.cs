using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float baseSpeed = 4f;          // speed with an empty backpack
    private float speedMultiplier = 1f;   // 1 = normal, 0.8 or 0.6 when heavy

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
    }

    void FixedUpdate()
    {
       
        rb.linearVelocity = input * baseSpeed * speedMultiplier;
    }

   
    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = multiplier;
    }
}