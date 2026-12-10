using UnityEngine;

// Empty can on the floor. Stepping on it makes high noise and it disappears.
// No points, doesn't go in the backpack.
public class CanTrap : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<Backpack>() == null) return;

        Noise.Make(NoiseLevel.High, transform.position);
        GameAudio.Play(Sfx.Can);
        Debug.Log("You kicked an empty can! (high noise)");
        HudMessage.Show("CLANG! You kicked an empty can. The zombies heard that.", HudMessage.Bad);
        Destroy(gameObject);
    }
}
