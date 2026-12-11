using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main menu: Play, How to Play, Quit. Built from code with UIBuilder.
public class MainMenu : MonoBehaviour
{
    public string gameScene = "Game";
    public int snowflakes = 90;

    GameObject menuGroup;
    GameObject howToGroup;
    GameObject rankingGroup;
    Button playButton;
    Button backButton;
    Button rankingBackButton;
    RankingTable rankingTable;

    RectTransform[] flakes;
    float[] flakeSpeed;
    RectTransform canvasRect;

    void Start()
    {
        Time.timeScale = 1f;
        Canvas canvas = UIBuilder.MakeCanvas("Menu Canvas", 0);
        canvasRect = (RectTransform)canvas.transform;

        UIBuilder.Panel(canvas.transform, "Background", UIBuilder.Background);
        MakeSnow(canvas.transform);

        // Main buttons
        menuGroup = new GameObject("Menu", typeof(RectTransform));
        menuGroup.transform.SetParent(canvas.transform, false);
        UIBuilder.Stretch((RectTransform)menuGroup.transform);

        Text title = UIBuilder.Label(menuGroup.transform, "LAST SHOP\nBEFORE WINTER", 110, TextAnchor.MiddleCenter, UIBuilder.TextColor);
        UIBuilder.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(1400, 300));

        Text tagline = UIBuilder.Label(menuGroup.transform, "No Risk? No Reward!", 40, TextAnchor.MiddleCenter, UIBuilder.Gold);
        UIBuilder.Place(tagline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1000, 60));

        Button[] buttons = UIBuilder.ButtonColumn(menuGroup.transform, new Vector2(0, -60), new Vector2(420, 80), 24,
            ("PLAY", Play),
            ("HOW TO PLAY", ShowHowToPlay),
            ("RANKING", ShowRanking),
            ("QUIT", Quit));
        playButton = buttons[0];

        // How to Play screen
        howToGroup = UIBuilder.Panel(canvas.transform, "How To Play", UIBuilder.PanelColor).gameObject;

        Text howTitle = UIBuilder.Label(howToGroup.transform, "HOW TO PLAY", 72, TextAnchor.MiddleCenter, UIBuilder.Ice);
        UIBuilder.Place(howTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(1200, 100));

        Text body = UIBuilder.Label(howToGroup.transform, UIBuilder.HowToPlayText, 26, TextAnchor.UpperCenter, UIBuilder.TextColor);
        body.supportRichText = true;
        UIBuilder.Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1700, 680));

        backButton = UIBuilder.MakeButton(howToGroup.transform, "BACK", HideHowToPlay);
        UIBuilder.Place((RectTransform)backButton.transform, new Vector2(0.5f, 0f), new Vector2(0, 100), new Vector2(360, 80));

        // Ranking screen
        rankingGroup = UIBuilder.Panel(canvas.transform, "Ranking", UIBuilder.PanelColor).gameObject;
        Text rankTitle = UIBuilder.Label(rankingGroup.transform, "RANKING", 72, TextAnchor.MiddleCenter, UIBuilder.Ice);
        UIBuilder.Place(rankTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(1200, 100));
        Text rankHint = UIBuilder.Label(rankingGroup.transform, "Only players who escape get in. Points first, then time left.", 28, TextAnchor.MiddleCenter, UIBuilder.Gold);
        UIBuilder.Place(rankHint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -185), new Vector2(1400, 50));
        rankingTable = new RankingTable(rankingGroup.transform, new Vector2(0, 10), 1000f, 36);
        rankingBackButton = UIBuilder.MakeButton(rankingGroup.transform, "BACK", HideRanking);
        UIBuilder.Place((RectTransform)rankingBackButton.transform, new Vector2(0.5f, 0f), new Vector2(0, 100), new Vector2(360, 80));
        rankingGroup.SetActive(false);

        HideHowToPlay();
    }

    void ShowRanking()
    {
        rankingTable.Refresh(-1);
        menuGroup.SetActive(false);
        rankingGroup.SetActive(true);
        UIBuilder.Select(rankingBackButton);
    }

    void HideRanking()
    {
        rankingGroup.SetActive(false);
        menuGroup.SetActive(true);
        UIBuilder.Select(playButton);
    }

    void Update()
    {
        Keyboard k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame)
        {
            if (howToGroup.activeSelf) HideHowToPlay();
            if (rankingGroup.activeSelf) HideRanking();
        }
        MoveSnow();
    }

    void Play()
    {
        SceneManager.LoadScene(gameScene);
    }

    void ShowHowToPlay()
    {
        menuGroup.SetActive(false);
        howToGroup.SetActive(true);
        UIBuilder.Select(backButton);
    }

    void HideHowToPlay()
    {
        howToGroup.SetActive(false);
        menuGroup.SetActive(true);
        UIBuilder.Select(playButton);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Simple falling snow made of small white squares
    void MakeSnow(Transform parent)
    {
        GameObject holder = new GameObject("Snow", typeof(RectTransform));
        holder.transform.SetParent(parent, false);
        UIBuilder.Stretch((RectTransform)holder.transform);

        flakes = new RectTransform[snowflakes];
        flakeSpeed = new float[snowflakes];
        for (int i = 0; i < snowflakes; i++)
        {
            GameObject go = new GameObject("Flake", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(holder.transform, false);
            Image img = go.GetComponent<Image>();
            img.raycastTarget = false;
            float size = Random.Range(4f, 10f);
            img.color = new Color(1f, 1f, 1f, Random.Range(0.25f, 0.8f));
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(Random.Range(0f, 1920f), Random.Range(0f, 1080f));
            flakes[i] = rt;
            flakeSpeed[i] = Random.Range(30f, 110f);
        }
    }

    void MoveSnow()
    {
        if (flakes == null) return;
        float width = canvasRect.rect.width;
        float height = canvasRect.rect.height;
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < flakes.Length; i++)
        {
            Vector2 p = flakes[i].anchoredPosition;
            p.y -= flakeSpeed[i] * dt;
            p.x += Mathf.Sin(Time.unscaledTime + i) * 15f * dt;
            if (p.y < -10f)
            {
                p.y = height + 10f;
                p.x = Random.Range(0f, width);
            }
            flakes[i].anchoredPosition = p;
        }
    }
}
