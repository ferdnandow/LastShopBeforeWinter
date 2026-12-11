using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Runs one match: 5 minute timer, pause, and the win/lose rules from CA1.
// The screens themselves are drawn by GameUI.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public Backpack backpack;
    public ZombieSpawner zombies;

    public float timeLimit = 300f;     // 5 minutes
    public int pointsToWin = 100;
    public string menuScene = "MainMenu";

    public float TimeLeft { get; private set; }
    public bool IsOver { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsPlaying => !IsOver && !IsPaused;

    public bool Won { get; private set; }
    public string EndTitle { get; private set; } = "";
    public string EndMessage { get; private set; } = "";

    public event Action OnEnded;
    public event Action<bool> OnPauseChanged;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        TimeLeft = timeLimit;
    }

    void Update()
    {
        Keyboard k = Keyboard.current;

        if (!IsOver)
        {
            if (k != null && k.escapeKey.wasPressedThisFrame && !UIBuilder.IsTyping())
            {
                SetPaused(!IsPaused);
            }

            if (!IsPaused)
            {
                TimeLeft -= Time.deltaTime;
                if (TimeLeft <= 0f)
                {
                    TimeLeft = 0f;
                    Lose("Time is up. Winter caught you inside.");
                }
            }
        }
        else if (k != null && k.rKey.wasPressedThisFrame && !UIBuilder.IsTyping())
        {
            Restart();
        }
    }

    public void SetPaused(bool paused)
    {
        if (IsOver) return;
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        OnPauseChanged?.Invoke(paused);
    }

    public void ReachExit(Backpack bag)
    {
        if (!IsPlaying) return;

        if (bag.Points >= pointsToWin)
        {
            End(true, "YOU SURVIVED", "You escaped with " + bag.Points + " points of supplies.");
        }
        else
        {
            Lose("You left with only " + bag.Points + " points. Not enough to survive the winter.");
        }
    }

    public void Lose(string reason)
    {
        if (!IsPlaying) return;
        End(false, "GAME OVER", reason);
    }

    void End(bool won, string title, string message)
    {
        IsOver = true;
        Won = won;
        EndTitle = title;
        EndMessage = message;
        Time.timeScale = 0f;
        Debug.Log(title + " - " + message);
        GameAudio.Play(won ? Sfx.Win : Sfx.Lose);
        OnEnded?.Invoke();
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }
}
