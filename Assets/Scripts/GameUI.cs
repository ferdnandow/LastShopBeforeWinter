using UnityEngine;
using UnityEngine.UI;

// In-game screens: HUD, pickup prompt, messages, pause menu, win/lose screen.
// Goes on the same object as the GameManager.
public class GameUI : MonoBehaviour
{
    public float messageTime = 2.5f;

    GameManager game;
    Backpack bag;
    ZombieSpawner zombies;

    Text pointsText, bagText, timeText, livesText, zombieText;
    Text promptText, messageText;
    float messageTimer;

    GameObject pauseGroup, pauseButtons, howToGroup, endGroup;
    Button resumeButton, howBackButton, playAgainButton;
    Text endTitle, endMessage, endStats;

    void OnEnable()
    {
        HudMessage.OnMessage += ShowMessage;
    }

    void OnDisable()
    {
        HudMessage.OnMessage -= ShowMessage;
        if (game != null)
        {
            game.OnEnded -= ShowEnd;
            game.OnPauseChanged -= ShowPause;
        }
    }

    void Start()
    {
        game = GameManager.Instance;
        bag = game.backpack;
        zombies = game.zombies;
        game.OnEnded += ShowEnd;
        game.OnPauseChanged += ShowPause;

        Canvas canvas = UIBuilder.MakeCanvas("Game Canvas", 10);
        BuildHud(canvas.transform);
        BuildPause(canvas.transform);
        BuildEnd(canvas.transform);
    }

    // ---------- HUD ----------

    void BuildHud(Transform root)
    {
        Image bar = UIBuilder.Panel(root, "HUD Bar", new Color(0f, 0f, 0f, 0.55f));
        RectTransform rt = bar.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(0f, -70f);
        rt.offsetMax = Vector2.zero;

        pointsText = HudText(bar.transform, 0.10f);
        bagText = HudText(bar.transform, 0.32f);
        timeText = HudText(bar.transform, 0.52f);
        livesText = HudText(bar.transform, 0.67f);
        zombieText = HudText(bar.transform, 0.86f);

        promptText = UIBuilder.Label(root, "", 34, TextAnchor.MiddleCenter, UIBuilder.TextColor);
        UIBuilder.Place(promptText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 170), new Vector2(1400, 50));

        messageText = UIBuilder.Label(root, "", 38, TextAnchor.MiddleCenter, Color.white);
        UIBuilder.Place(messageText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 100), new Vector2(1600, 60));
    }

    Text HudText(Transform parent, float x)
    {
        Text t = UIBuilder.Label(parent, "", 34, TextAnchor.MiddleCenter, UIBuilder.TextColor);
        t.supportRichText = true;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = new Vector2(x, 0f);
        rt.anchorMax = new Vector2(x, 1f);
        rt.sizeDelta = new Vector2(420f, 0f);
        rt.anchoredPosition = Vector2.zero;
        return t;
    }

    void Update()
    {
        if (game == null) return;
        UpdateHud();

        if (messageTimer > 0f)
        {
            messageTimer -= Time.unscaledDeltaTime;
            Color c = messageText.color;
            c.a = Mathf.Clamp01(messageTimer / 0.5f);
            messageText.color = c;
        }
    }

    void UpdateHud()
    {
        int points = bag.Points;
        string pointsColor = points >= game.pointsToWin ? "#8CFF8C" : "#FFFFFF";
        pointsText.text = "POINTS  <color=" + pointsColor + ">" + points + "</color> / " + game.pointsToWin;

        float speed = bag.SpeedPercent;
        string bagColor = speed >= 100f ? "#FFFFFF" : (speed >= 80f ? "#FFD25A" : "#FF8070");
        bagText.text = "BAG  <color=" + bagColor + ">" + bag.Weight.ToString("0.#") + " / " + bag.maxWeight +
                       " kg</color>  <size=26>(speed " + Mathf.RoundToInt(speed) + "%)</size>";

        int minutes = Mathf.FloorToInt(game.TimeLeft / 60f);
        int seconds = Mathf.FloorToInt(game.TimeLeft % 60f);
        string timeColor = game.TimeLeft <= 60f ? "#FF8070" : "#FFFFFF";
        timeText.text = "TIME  <color=" + timeColor + ">" + minutes + ":" + seconds.ToString("00") + "</color>";

        livesText.text = "LIVES  <color=" + (bag.Lives > 0 ? "#FFD25A" : "#FFFFFF") + ">" + bag.Lives + "</color>";

        if (zombies != null)
        {
            zombieText.text = "ZOMBIES  " + zombies.ZombieCount +
                              "  <size=26>(next in " + Mathf.CeilToInt(zombies.TimeToNext) + "s)</size>";
        }

        Item near = game.IsPlaying ? bag.NearestItem() : null;
        if (near != null)
        {
            bool fits = bag.Weight + near.weight <= bag.maxWeight;
            string info = near.points > 0 ? near.points + " pts, " : "speed boost, ";
            promptText.text = (fits ? "<color=#9FD3FF>[SPACE]</color> " : "<color=#FF8070>TOO HEAVY</color> ") +
                              near.itemName + "  <size=26>(" + info + near.weight + " kg, " +
                              near.noise.ToString().ToLower() + " noise)</size>";
        }
        else
        {
            promptText.text = "";
        }
    }

    void ShowMessage(string text, Color color)
    {
        if (messageText == null) return;
        messageText.text = text;
        messageText.color = color;
        messageTimer = messageTime;
    }

    // ---------- Pause ----------

    void BuildPause(Transform root)
    {
        pauseGroup = UIBuilder.Panel(root, "Pause", new Color(0f, 0f, 0f, 0.7f)).gameObject;

        pauseButtons = new GameObject("Pause Buttons", typeof(RectTransform));
        pauseButtons.transform.SetParent(pauseGroup.transform, false);
        UIBuilder.Stretch((RectTransform)pauseButtons.transform);

        Text title = UIBuilder.Label(pauseButtons.transform, "PAUSED", 90, TextAnchor.MiddleCenter, UIBuilder.Ice);
        UIBuilder.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1000, 120));

        Button[] buttons = UIBuilder.ButtonColumn(pauseButtons.transform, new Vector2(0, 90), new Vector2(420, 80), 24,
            ("RESUME", () => game.SetPaused(false)),
            ("HOW TO PLAY", ShowHowToPlay),
            ("RESTART", () => game.Restart()),
            ("MAIN MENU", () => game.GoToMenu()));
        resumeButton = buttons[0];

        howToGroup = UIBuilder.Panel(pauseGroup.transform, "How To Play", UIBuilder.PanelColor).gameObject;
        Text howTitle = UIBuilder.Label(howToGroup.transform, "HOW TO PLAY", 72, TextAnchor.MiddleCenter, UIBuilder.Ice);
        UIBuilder.Place(howTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(1200, 100));
        Text body = UIBuilder.Label(howToGroup.transform, UIBuilder.HowToPlayText, 28, TextAnchor.UpperCenter, UIBuilder.TextColor);
        body.supportRichText = true;
        UIBuilder.Place(body.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 700));
        howBackButton = UIBuilder.MakeButton(howToGroup.transform, "BACK", HideHowToPlay);
        UIBuilder.Place((RectTransform)howBackButton.transform, new Vector2(0.5f, 0f), new Vector2(0, 100), new Vector2(360, 80));

        howToGroup.SetActive(false);
        pauseGroup.SetActive(false);
    }

    void ShowPause(bool paused)
    {
        pauseGroup.SetActive(paused);
        HideHowToPlay();
        if (paused) UIBuilder.Select(resumeButton);
    }

    void ShowHowToPlay()
    {
        pauseButtons.SetActive(false);
        howToGroup.SetActive(true);
        UIBuilder.Select(howBackButton);
    }

    void HideHowToPlay()
    {
        howToGroup.SetActive(false);
        pauseButtons.SetActive(true);
        UIBuilder.Select(resumeButton);
    }

    // ---------- Win / lose ----------

    void BuildEnd(Transform root)
    {
        endGroup = UIBuilder.Panel(root, "End Screen", new Color(0f, 0f, 0f, 0.8f)).gameObject;

        endTitle = UIBuilder.Label(endGroup.transform, "", 110, TextAnchor.MiddleCenter, Color.white);
        UIBuilder.Place(endTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 270), new Vector2(1400, 140));

        endMessage = UIBuilder.Label(endGroup.transform, "", 40, TextAnchor.MiddleCenter, UIBuilder.TextColor);
        UIBuilder.Place(endMessage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1500, 100));

        endStats = UIBuilder.Label(endGroup.transform, "", 34, TextAnchor.MiddleCenter, UIBuilder.Ice);
        UIBuilder.Place(endStats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1500, 60));

        Button[] buttons = UIBuilder.ButtonColumn(endGroup.transform, new Vector2(0, -80), new Vector2(420, 80), 24,
            ("PLAY AGAIN", () => game.Restart()),
            ("MAIN MENU", () => game.GoToMenu()));
        playAgainButton = buttons[0];

        endGroup.SetActive(false);
    }

    void ShowEnd()
    {
        pauseGroup.SetActive(false);
        promptText.text = "";

        endTitle.text = game.EndTitle;
        endTitle.color = game.Won ? new Color(0.55f, 1f, 0.55f) : new Color(1f, 0.4f, 0.35f);
        endMessage.text = game.EndMessage;

        float played = game.timeLimit - game.TimeLeft;
        int minutes = Mathf.FloorToInt(played / 60f);
        int seconds = Mathf.FloorToInt(played % 60f);
        endStats.text = "Points " + bag.Points + "   |   Items " + bag.ItemsTaken +
                        "   |   Bag " + bag.Weight.ToString("0.#") + " kg   |   Time " + minutes + ":" + seconds.ToString("00");

        endGroup.SetActive(true);
        UIBuilder.Select(playAgainButton);
    }
}
