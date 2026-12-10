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

    public float Interval { get; private set; }
    public float TimeToNext { get; private set; }
    public int ZombieCount { get; private set; }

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
    }

    void Update()
    {
        TimeToNext -= Time.deltaTime;
        if (TimeToNext <= 0f)
        {
            Spawn();
            TimeToNext = Interval;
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
        Vector3 pos = door.position;
        if (GridMap.Instance != null)
        {
            pos = GridMap.Instance.CellCenter(GridMap.Instance.NearestWalkable(door.position));
        }
        Instantiate(zombiePrefab, pos, Quaternion.identity, transform);
        ZombieCount++;
    }
}
