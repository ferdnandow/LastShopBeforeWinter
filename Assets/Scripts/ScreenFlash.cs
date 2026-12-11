using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Tela piscando em vermelho quando entra zumbi novo.
// GameUI cria a Image por codigo e chama Init, entao nao precisa montar nada na cena.
// No spawner de zumbi: ScreenFlash.Instance?.Flash();
public class ScreenFlash : MonoBehaviour
{
    public static ScreenFlash Instance { get; private set; }

    [SerializeField] private Image flashImage;
    [SerializeField] private float duration = 2f;      // tempo total piscando
    [SerializeField] private int pulses = 4;           // quantas piscadas em 2 s
    [SerializeField] private float maxAlpha = 0.35f;   // forca do vermelho

    private Coroutine running;

    // Alpha atual (0..maxAlpha), usado pra piscar a mensagem junto
    public float Strength => flashImage != null && maxAlpha > 0f ? flashImage.color.a / maxAlpha : 0f;

    private void Awake()
    {
        Instance = this;
        SetAlpha(0f);
    }

    // limpa a referencia quando a cena troca, assim ScreenFlash.Instance?.Flash() fica seguro
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Init(Image image)
    {
        flashImage = image;
        SetAlpha(0f);
    }

    public void Flash()
    {
        if (flashImage == null) return;
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(FlashRoutine());
    }

    // Some na hora (ex.: quando o jogo acaba no meio de uma piscada)
    public void Stop()
    {
        if (running != null) StopCoroutine(running);
        running = null;
        SetAlpha(0f);
    }

    private IEnumerator FlashRoutine()
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime; // para junto com o pause
            // onda de 0 a 1, "pulses" vezes, e vai enfraquecendo no final
            float wave = Mathf.Abs(Mathf.Sin(t / duration * pulses * Mathf.PI));
            float fade = 1f - (t / duration) * 0.5f;
            SetAlpha(wave * maxAlpha * fade);
            yield return null;
        }
        SetAlpha(0f);
        running = null;
    }

    private void SetAlpha(float a)
    {
        if (flashImage == null) return;
        Color c = flashImage.color;
        c.a = a;
        flashImage.color = c;
    }
}
