using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Effects drawn on top of the map, on their own canvas so the dark 2D lighting doesn't hide them:
//  - Noise ring: shows how far a noise travels (the zombies' hearing range). Risk you can see.
//  - Popups: "+15" floating up from an item you take, "SPEED 80%" when the bag gets heavier.
public class WorldFx : MonoBehaviour
{
    static WorldFx instance;

    class Fx
    {
        public RectTransform rt;
        public Graphic graphic;
        public Vector3 world;
        public float age, life, radius;
        public bool ring;
        public Color color;
    }

    readonly List<Fx> active = new List<Fx>();
    Canvas canvas;
    Sprite ringSprite;
    Camera cam;

    public static void Create()
    {
        if (instance != null) return;
        Canvas c = UIBuilder.MakeCanvas("World FX Canvas", 5);
        instance = c.gameObject.AddComponent<WorldFx>();
        instance.canvas = c;
        instance.ringSprite = MakeRing(512, 3f);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // radius in world units (1 tile = 1 unit, same as Noise.HearingRange)
    public static void Ring(Vector3 world, float radius, Color color)
    {
        if (instance == null) return;
        GameObject go = new GameObject("Noise Ring", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(instance.canvas.transform, false);
        Image img = go.GetComponent<Image>();
        img.sprite = instance.ringSprite;
        img.raycastTarget = false;
        img.color = color;
        instance.active.Add(new Fx { rt = img.rectTransform, graphic = img, world = world, life = 1.4f, radius = radius, ring = true, color = color });
    }

    public static void Popup(Vector3 world, string text, Color color, int size = 44)
    {
        if (instance == null) return;
        Text t = UIBuilder.Label(instance.canvas.transform, text, size, TextAnchor.MiddleCenter, color);
        t.resizeTextForBestFit = false;
        t.rectTransform.sizeDelta = new Vector2(600, 80);
        instance.active.Add(new Fx { rt = t.rectTransform, graphic = t, world = world, life = 1.2f, color = color });
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        float pixelsPerUnit = Screen.height / (2f * cam.orthographicSize);
        float scale = canvas.scaleFactor;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Fx fx = active[i];
            fx.age += Time.deltaTime;   // stops while paused
            float t = fx.age / fx.life;
            if (t >= 1f || fx.rt == null)
            {
                if (fx.rt != null) Destroy(fx.rt.gameObject);
                active.RemoveAt(i);
                continue;
            }

            Color c = fx.color;
            if (fx.ring)
            {
                // Grows fast to the full hearing range, then fades out
                float grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(fx.age / 0.45f), 3f);
                float d = fx.radius * 2f * grow * pixelsPerUnit / scale;
                fx.rt.sizeDelta = new Vector2(d, d);
                fx.rt.position = cam.WorldToScreenPoint(fx.world);
                c.a *= t < 0.5f ? 1f : 1f - (t - 0.5f) / 0.5f;
            }
            else
            {
                Vector3 p = cam.WorldToScreenPoint(fx.world);
                fx.rt.position = p + new Vector3(0f, (40f + 70f * t) * scale, 0f);
                c.a *= t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            }
            fx.graphic.color = c;
        }
    }

    // A thin white circle; the Image colour tints it
    static Sprite MakeRing(int size, float thickness)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float r = size / 2f - 2f;
        Color32[] px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - size / 2f, dy = y + 0.5f - size / 2f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float edge = Mathf.Clamp01(thickness - Mathf.Abs(dist - (r - thickness)));
                // faint fill inside, so the whole area reads as "this is where they hear you"
                float fill = dist < r - thickness ? 0.06f : 0f;
                byte a = (byte)(Mathf.Max(edge, fill) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
