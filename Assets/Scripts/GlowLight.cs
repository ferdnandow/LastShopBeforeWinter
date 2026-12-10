using UnityEngine;
using UnityEngine.Rendering.Universal;

// Adds a small 2D point light to this object (player light, exit, zombie door,
// item glow). Can pulse slowly so important things catch the eye in the dark.
public class GlowLight : MonoBehaviour
{
    public Color color = Color.white;
    public float radius = 3f;
    public float intensity = 1f;
    [Range(0f, 1f)] public float pulse = 0f;   // 0 = steady light
    public float pulseSpeed = 2f;

    private Light2D light2D;
    private float phase;

    void Start()
    {
        GameObject go = new GameObject("Light");
        go.transform.SetParent(transform, false);

        light2D = go.AddComponent<Light2D>();
        light2D.lightType = Light2D.LightType.Point;
        light2D.color = color;
        light2D.intensity = intensity;
        light2D.pointLightInnerRadius = radius * 0.15f;
        light2D.pointLightOuterRadius = radius;
        light2D.falloffIntensity = 0.6f;

        phase = Random.value * 10f;
    }

    void Update()
    {
        if (light2D == null || pulse <= 0f) return;
        light2D.intensity = intensity * (1f + Mathf.Sin(Time.time * pulseSpeed + phase) * pulse);
    }

    // Item glow colours from CA1: grey = common, blue = rare, gold = very rare
    public static void AddRarityGlow(GameObject target, Rarity rarity)
    {
        if (target.GetComponent<GlowLight>() != null) return;

        GlowLight glow = target.AddComponent<GlowLight>();
        switch (rarity)
        {
            case Rarity.Common:
                glow.color = new Color(0.8f, 0.82f, 0.88f);
                glow.radius = 1.3f;
                glow.intensity = 0.7f;
                break;
            case Rarity.Rare:
                glow.color = new Color(0.35f, 0.6f, 1f);
                glow.radius = 1.7f;
                glow.intensity = 1.2f;
                glow.pulse = 0.15f;
                break;
            case Rarity.VeryRare:
                glow.color = new Color(1f, 0.78f, 0.25f);
                glow.radius = 2.3f;
                glow.intensity = 1.6f;
                glow.pulse = 0.3f;
                break;
        }
    }
}
