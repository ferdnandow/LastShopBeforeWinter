using UnityEngine;
using UnityEngine.Tilemaps;

// Camera follows the player but never shows outside the shop.
// The map is bigger than the screen, so you can't see zombies coming from far away.
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Tilemap bounds;          // the Floor tilemap
    public float smoothTime = 0.15f;

    private Camera cam;
    private Vector3 velocity;
    private Bounds mapBounds;

    void Awake()
    {
        cam = GetComponent<Camera>();
        bounds.CompressBounds();
        mapBounds = bounds.localBounds;
        mapBounds.center += bounds.transform.position;
    }

    void Start()
    {
        if (target != null) transform.position = Clamp(target.position);
    }

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 goal = Clamp(target.position);
        transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, smoothTime);
    }

    Vector3 Clamp(Vector3 pos)
    {
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        float x = mapBounds.size.x > halfW * 2
            ? Mathf.Clamp(pos.x, mapBounds.min.x + halfW, mapBounds.max.x - halfW)
            : mapBounds.center.x;
        float y = mapBounds.size.y > halfH * 2
            ? Mathf.Clamp(pos.y, mapBounds.min.y + halfH, mapBounds.max.y - halfH)
            : mapBounds.center.y;

        return new Vector3(x, y, transform.position.z);
    }
}
