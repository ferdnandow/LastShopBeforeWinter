using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Runs one match: 5 minute timer, win/lose rules from CA1, temporary HUD.
// (The HUD uses OnGUI for now. It will be replaced by the real UI later.)
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public Backpack backpack;
    public ZombieSpawner zombies;

    public float timeLimit = 300f;     // 5 minutes
    public int pointsToWin = 100;

    public float TimeLeft { get; private set; }
    public bool IsPlaying { get; private set; }

    private string endTitle = "";
    private string endMessage = "";

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        TimeLeft = timeLimit;
        IsPlaying = true;
    }

    void Update()
    {
        if (IsPlaying)
        {
            TimeLeft -= Time.deltaTime;
            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                Lose("Time is up. Winter caught you inside.");
            }
        }
        else
        {
            Keyboard k = Keyboard.current;
            if (k != null && k.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }

    public void ReachExit(Backpack bag)
    {
        if (!IsPlaying) return;

        if (bag.Points >= pointsToWin)
        {
            End("YOU SURVIVED", "You escaped with " + bag.Points + " points.");
        }
        else
        {
            Lose("You left with " + bag.Points + " points. Not enough to survive the winter.");
        }
    }

    public void Lose(string reason)
    {
        if (!IsPlaying) return;
        End("GAME OVER", reason);
    }

    void End(string title, string message)
    {
        IsPlaying = false;
        endTitle = title;
        endMessage = message;
        Time.timeScale = 0f;
        Debug.Log(title + " - " + message);
    }

    void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 22 };
        style.normal.textColor = Color.white;

        int points = backpack != null ? backpack.Points : 0;
        float weight = backpack != null ? backpack.Weight : 0f;
        float maxWeight = backpack != null ? backpack.maxWeight : 0f;
        int minutes = Mathf.FloorToInt(TimeLeft / 60f);
        int seconds = Mathf.FloorToInt(TimeLeft % 60f);
        string next = zombies != null ? Mathf.CeilToInt(zombies.TimeToNext) + "s" : "-";

        GUI.Box(new Rect(0, 0, Screen.width, 40), GUIContent.none);
        GUI.Label(new Rect(20, 6, Screen.width, 34),
            "POINTS: " + points + "/" + pointsToWin +
            "     BAG: " + weight.ToString("0.#") + "/" + maxWeight + " KG" +
            "     TIME: " + minutes + ":" + seconds.ToString("00") +
            "     NEXT ZOMBIE: " + next, style);

        if (!IsPlaying)
        {
            GUIStyle big = new GUIStyle(style) { fontSize = 48, alignment = TextAnchor.MiddleCenter };
            GUIStyle small = new GUIStyle(style) { alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none);
            GUI.Label(new Rect(0, Screen.height / 2 - 80, Screen.width, 60), endTitle, big);
            GUI.Label(new Rect(0, Screen.height / 2, Screen.width, 40), endMessage, small);
            GUI.Label(new Rect(0, Screen.height / 2 + 50, Screen.width, 40), "Press R to play again", small);
        }
    }
}
