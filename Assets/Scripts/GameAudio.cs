using UnityEngine;
using UnityEngine.SceneManagement;

public enum Sfx { PickupLow, PickupMedium, PickupHigh, Can, ZombieSpotted, ZombieSpawn, LifeLost, Win, Lose, Click, Alarm }

// All music and sound effects. Lives in Assets/Resources/GameAudio.prefab:
// drag the sound files onto that prefab in the Inspector.
// It loads itself when the game starts and stays between scenes.
// Any slot left empty is just silent, nothing breaks.
public class GameAudio : MonoBehaviour
{
    static GameAudio instance;

    [Header("Music (Incompetech)")]
    public AudioClip menuMusic;
    public AudioClip gameMusic;
    [Range(0f, 1f)] public float musicVolume = 0.5f;

    [Header("Sound effects (Pixabay)")]
    public AudioClip pickupLow;
    public AudioClip pickupMedium;
    public AudioClip pickupHigh;
    public AudioClip can;
    public AudioClip zombieSpotted;
    public AudioClip zombieSpawn;
    public AudioClip lifeLost;
    public AudioClip win;
    public AudioClip lose;
    public AudioClip click;
    [Tooltip("Alarm when a new zombie comes in (with the red screen flash)")]
    public AudioClip alarm;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;

    [Tooltip("Same sound can't repeat faster than this (stops 3 zombies groaning at once)")]
    public float minGap = 0.4f;

    AudioSource music;
    AudioSource sfx;
    float[] lastPlayed = new float[System.Enum.GetValues(typeof(Sfx)).Length];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (instance != null) return;
        GameAudio prefab = Resources.Load<GameAudio>("GameAudio");
        if (prefab == null) return;
        instance = Instantiate(prefab);
        instance.name = "GameAudio";
        DontDestroyOnLoad(instance.gameObject);
    }

    void Awake()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        music.ignoreListenerPause = true;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.ignoreListenerPause = true;

        for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = -10f;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusic(scene.name == "MainMenu" ? menuMusic : gameMusic);
    }

    void PlayMusic(AudioClip clip)
    {
        if (music.clip == clip && music.isPlaying) return;
        music.clip = clip;
        music.volume = musicVolume;
        if (clip != null) music.Play();
        else music.Stop();
    }

    void Update()
    {
        // Quieter music while paused, none after the game ends
        GameManager gm = GameManager.Instance;
        float target = musicVolume;
        if (gm != null)
        {
            if (gm.IsOver) target = 0f;
            else if (gm.IsPaused) target = musicVolume * 0.4f;
        }
        music.volume = Mathf.MoveTowards(music.volume, target, Time.unscaledDeltaTime);
    }

    public static void Play(Sfx sound)
    {
        if (instance == null) return;
        AudioClip clip = instance.ClipFor(sound);
        if (clip == null) return;

        int i = (int)sound;
        if (Time.unscaledTime - instance.lastPlayed[i] < instance.minGap) return;
        instance.lastPlayed[i] = Time.unscaledTime;
        instance.sfx.PlayOneShot(clip, instance.sfxVolume);
    }

    public static void PickUp(NoiseLevel noise)
    {
        Play(noise == NoiseLevel.Low ? Sfx.PickupLow : noise == NoiseLevel.Medium ? Sfx.PickupMedium : Sfx.PickupHigh);
    }

    AudioClip ClipFor(Sfx sound)
    {
        switch (sound)
        {
            case Sfx.PickupLow: return pickupLow;
            case Sfx.PickupMedium: return pickupMedium;
            case Sfx.PickupHigh: return pickupHigh;
            case Sfx.Can: return can;
            case Sfx.ZombieSpotted: return zombieSpotted;
            case Sfx.ZombieSpawn: return zombieSpawn;
            case Sfx.LifeLost: return lifeLost;
            case Sfx.Win: return win;
            case Sfx.Lose: return lose;
            case Sfx.Alarm: return alarm;
            default: return click;
        }
    }
}
