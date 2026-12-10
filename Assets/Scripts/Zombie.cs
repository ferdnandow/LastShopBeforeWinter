using System.Collections.Generic;
using UnityEngine;

// Zombie brain with three states:
//  Wander      - walks slowly to random spots in the shop
//  Chase       - sees the player and runs after them
//  Investigate - goes to where it last saw the player, or to a noise, and looks around
// Shelves block its sight, so the player can lose a zombie by breaking line of sight.
// One touch and the game is over.
[RequireComponent(typeof(Rigidbody2D))]
public class Zombie : MonoBehaviour
{
    public enum State { Wander, Chase, Investigate }

    [Header("Speed (player base speed is 4, 2.4 with a heavy bag)")]
    public float speed = 2.8f;           // chasing
    public float investigateSpeed = 2.2f;
    public float wanderSpeed = 1.3f;

    [Header("Senses")]
    public float sightRange = 10f;       // tiles
    public float searchRadius = 3f;      // after losing you it keeps searching around that spot
    public float wanderRadius = 6f;

    public State CurrentState { get; private set; } = State.Wander;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private GlowLight glow;
    private float baseGlow;

    private List<Vector3> path = new List<Vector3>();
    private int pathIndex;
    private Vector3 lastSeen;
    private bool seesPlayer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        glow = GetComponent<GlowLight>();
        if (glow != null) baseGlow = glow.intensity;
    }

    void OnEnable()
    {
        Noise.OnNoiseAt += Hear;
    }

    void OnDisable()
    {
        Noise.OnNoiseAt -= Hear;
    }

    void Start()
    {
        PickWanderSpot();
    }

    void Update()
    {
        GridMap map = GridMap.Instance;
        if (map == null || map.target == null) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        seesPlayer = CanSeePlayer();
        if (seesPlayer)
        {
            lastSeen = map.target.position;
            if (CurrentState != State.Chase)
            {
                SetState(State.Chase);
                HudMessage.Show("A zombie spotted you!", HudMessage.Bad);
            }
            return;
        }

        switch (CurrentState)
        {
            case State.Chase:
                // Lost sight: go to the last place the player was seen
                GoTo(lastSeen, State.Investigate);
                break;

            case State.Investigate:
                // Reached the spot: keep searching close by, never stand still
                if (pathIndex >= path.Count)
                {
                    GoTo(GridMap.Instance.RandomWalkableNear(transform.position, searchRadius), State.Wander);
                }
                break;

            case State.Wander:
                if (pathIndex >= path.Count) PickWanderSpot();
                break;
        }
    }

    void FixedUpdate()
    {
        GridMap map = GridMap.Instance;
        if (map == null || map.target == null) return;

        Vector2 newPos = rb.position;

        if (CurrentState == State.Chase && seesPlayer)
        {
            // Nothing in the way: run straight at the player
            newPos = Vector2.MoveTowards(rb.position, map.target.position, speed * Time.fixedDeltaTime);
        }
        else
        {
            // Follow the path. Leftover movement carries on to the next tile,
            // so the zombie never stops for a frame at a tile centre.
            float budget = (CurrentState == State.Investigate ? investigateSpeed :
                            CurrentState == State.Chase ? speed : wanderSpeed) * Time.fixedDeltaTime;
            while (budget > 0f && pathIndex < path.Count)
            {
                Vector2 next = path[pathIndex];
                float d = Vector2.Distance(newPos, next);
                if (d <= budget)
                {
                    newPos = next;
                    budget -= d;
                    pathIndex++;
                }
                else
                {
                    newPos = Vector2.MoveTowards(newPos, next, budget);
                    budget = 0f;
                }
            }
        }
        if (sr != null && Mathf.Abs(newPos.x - rb.position.x) > 0.001f)
        {
            sr.flipX = newPos.x < rb.position.x;
        }
        rb.MovePosition(newPos);
    }

    bool CanSeePlayer()
    {
        GridMap map = GridMap.Instance;
        Vector3 player = map.target.position;
        if (Vector2.Distance(transform.position, player) > sightRange) return false;
        return map.HasLineOfSight(transform.position, player);
    }

    // Noise pulls zombies that are close enough to hear it
    void Hear(NoiseLevel level, Vector3 position)
    {
        if (CurrentState == State.Chase) return;
        if (Vector2.Distance(transform.position, position) > Noise.HearingRange(level)) return;
        GoTo(position, State.Investigate);
    }

    void GoTo(Vector3 target, State state)
    {
        path = GridMap.Instance.FindPath(transform.position, target);
        pathIndex = 0;
        SetState(state);
    }

    void PickWanderSpot()
    {
        GoTo(GridMap.Instance.RandomWalkableNear(transform.position, wanderRadius), State.Wander);
    }

    void SetState(State state)
    {
        CurrentState = state;
        // Eyes glow brighter while it hunts you
        if (glow != null)
        {
            glow.intensity = state == State.Chase ? baseGlow * 2.5f : baseGlow;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<Backpack>() != null && GameManager.Instance != null)
        {
            GameManager.Instance.Lose("A zombie got you!");
        }
    }
}
