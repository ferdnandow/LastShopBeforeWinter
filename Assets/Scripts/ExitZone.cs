using UnityEngine;

// Put on the Exit with a trigger collider. Walking into it ends the run.
public class ExitZone : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        Backpack backpack = other.GetComponent<Backpack>();
        if (backpack != null && GameManager.Instance != null)
        {
            GameManager.Instance.ReachExit(backpack);
        }
    }
}
