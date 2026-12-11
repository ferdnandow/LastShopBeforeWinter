using System;
using UnityEngine;

// One zombie comes through the door every 30 seconds.
// Every noise makes them come faster (CA1: low -1 s, medium -3 s, high -5 s),
// never faster than one every 5 seconds.
public class ZombieSpawner : MonoBehaviour
{
    public Zombie zombiePrefab;
    public Transform door;

    public float startInterval = 30f;
    public float minInterval = 5f;

    // Zombies already in the shop when the game starts, a few seconds apart
    public int zombiesAtStart = 1;
    public float startGap = 3f;
    int startLeft;

    public float Interval { get; private set; }
    public float TimeToNext { get; private set; }
    public int ZombieCount { get; private set; }

    // A zombie came in during the game (not the ones already there at the start)
    public static event Action OnNewZombie;

    void OnEnable()
    {
        Noise.OnNoise += HandleNoise;
    }

    void OnDisable()
    {
        Noise.OnNoise -= HandleNoise;
    }

    void Start()
    {
        Interval = startInterval;
        TimeToNext = Interval;
        startLeft = zombiesAtStart;
        if (startLeft > 0)
        {
            Spawn();
            startLeft--;
        }
        if (startLeft > 0)
        {
            InvokeRepeating(nameof(SpawnStartZombie), startGap, startGap);
        }
    }

    void SpawnStartZombie()
    {
        Spawn();
        startLeft--;
        if (startLeft <= 0)
        {
            CancelInvoke(nameof(SpawnStartZombie));
        }
    }

    void Update()
    {
        if (zombiePrefab == null)
        {
            return;
        }
        TimeToNext -= Time.deltaTime;
        if (TimeToNext <= 0f)
        {
            Spawn();
            TimeToNext = Interval;
            OnNewZombie?.Invoke();
        }
    }

    void HandleNoise(NoiseLevel level)
    {
        float seconds = Noise.SecondsFor(level);
        Interval = Mathf.Max(minInterval, Interval - seconds);
        // The next zombie also comes sooner right away
        TimeToNext = Mathf.Max(0f, Mathf.Min(TimeToNext - seconds, Interval));
    }

    void Spawn()
    {
        if (zombiePrefab == null)
        {
            Debug.LogError("ZombieSpawner: no zombie prefab set");
            enabled = false;
            return;
        }
        Vector3 pos = door.position;
        if (GridMap.Instance != null)
        {
            // One tile inside the shop, not in the doorway: a zombie standing in the doorway
            // could be shoved out of the map by the next one coming in
            Vector3 inward = new Vector3(door.position.x > 0f ? -1f : 1f, 0f, 0f);
            pos = GridMap.Instance.CellCenter(GridMap.Instance.NearestWalkable(door.position + inward));
            pos += (Vector3)(UnityEngine.Random.insideUnitCircle * 0.15f);
        }
        Door doorAnim = door.GetComponent<Door>();
        if (doorAnim != null) doorAnim.OpenFor(1.2f);
        GameAudio.Play(Sfx.ZombieSpawn);
        Instantiate(zombiePrefab, pos, Quaternion.identity, transform);
        ZombieCount++;
    }
}
