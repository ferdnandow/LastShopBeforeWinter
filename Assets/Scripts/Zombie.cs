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
    [Tooltip("Blind spot behind the zombie, in degrees. It sees in front and to the sides, never behind.")]
    public float blindSpotAngle = 90f;
    [Tooltip("Right next to it, the zombie notices you even from behind")]
    public float closeSense = 1.2f;
    [Tooltip("Chance that a new wander spot is picked near the player instead of near the zombie")]
    [Range(0f, 1f)] public float huntChance = 0.4f;
    public float huntRadius = 7f;
    public float searchRadius = 3f;      // after losing you it keeps searching around that spot
    public float wanderRadius = 6f;
    [Tooltip("Half the zombie's width, used so it doesn't cut through shelf corners")]
    public float bodyRadius = 0.35f;
    [Tooltip("How close two zombies can get before they push each other apart")]
    public float personalSpace = 0.7f;
    [Tooltip("Same value as the player's: one zombie can't out-push the player, two can")]
    public float pushStrength = 60f;

    // Every zombie in the shop, so they can keep apart from each other
    private static readonly List<Zombie> all = new List<Zombie>();

    public State CurrentState { get; private set; } = State.Wander;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Collider2D solidBody;
    private GlowLight glow;
    private float baseGlow;

    private List<Vector3> path = new List<Vector3>();
    private int pathIndex;
    private Vector3 lastSeen;
    private bool seesPlayer;
    private float stunTimer;
    private Vector2 facing = Vector2.right;   // where it looks: the way it walks

    // Stuck check: if it hasn't really moved for a while, it's caught on a corner
    // or another zombie, so it steps back to the middle of its tile and finds a new way.
    [Tooltip("Seconds without real movement before the zombie looks for another way")]
    public float stuckTime = 0.75f;
    private Vector2 stuckCheckPos;
    private float stuckTimer;
    private int unstickTries;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        // A real physics body with the same mass as the player, so pushing is fair
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.mass = 1f;
        rb.linearDamping = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        sr = GetComponent<SpriteRenderer>();
        glow = GetComponent<GlowLight>();
        if (glow != null) baseGlow = glow.intensity;

        // The main collider is a trigger (to catch the player), so it passes through things.
        // This solid body lets the zombie shove shopping carts out of its way.
        GameObject body = new GameObject("Body");
        body.layer = gameObject.layer;
        body.transform.SetParent(transform, false);
        CircleCollider2D solid = body.AddComponent<CircleCollider2D>();
        solid.radius = bodyRadius * 0.85f;
        solidBody = solid;
    }

    void OnEnable()
    {
        Noise.OnNoiseAt += Hear;
        // Zombie bodies don't hit each other with physics (two of them head-on in a
        // one-tile aisle pushed equally hard and both got stuck forever).
        // They still keep apart with KeepApart, which can give way. Carts and the player still collide.
        foreach (Zombie other in all)
        {
            if (other.solidBody != null && solidBody != null) Physics2D.IgnoreCollision(solidBody, other.solidBody);
        }
        all.Add(this);
    }

    void OnDisable()
    {
        Noise.OnNoiseAt -= Hear;
        all.Remove(this);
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

        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            seesPlayer = false;
            return;
        }

        seesPlayer = CanSeePlayer();
        if (seesPlayer)
        {
            lastSeen = map.target.position;
            if (CurrentState != State.Chase)
            {
                SetState(State.Chase);
                HudMessage.Show("A zombie spotted you!", HudMessage.Bad);
                GameAudio.Play(Sfx.ZombieSpotted);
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
        if (stunTimer > 0f)
        {
            Drive(Vector2.zero, 0f);
            return;
        }

        if (CurrentState == State.Chase && seesPlayer)
        {
            if (map.HasClearWay(rb.position, map.target.position, bodyRadius))
            {
                // Room for the whole body: run straight at the player
                newPos = Vector2.MoveTowards(rb.position, map.target.position, speed * Time.fixedDeltaTime);
            }
            else
            {
                // A shelf corner is in the way: go round it through the tile centres
                newPos = Vector2.MoveTowards(rb.position, map.NextStep(transform.position), speed * Time.fixedDeltaTime);
            }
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
        // Look the way it walks (turns smoothly, so it doesn't spin round every tile)
        Vector2 walk = newPos - rb.position;
        if (walk.sqrMagnitude > 0.000001f)
        {
            facing = Vector2.Lerp(facing, walk.normalized, 0.15f).normalized;
        }
        float maxSpeed = (CurrentState == State.Chase ? speed :
                          CurrentState == State.Investigate ? investigateSpeed : wanderSpeed) * 1.2f;
        Vector2 step = KeepApart(newPos, newPos - rb.position, map) - rb.position;
        Drive(step / Time.fixedDeltaTime, maxSpeed);

        // Running straight at a visible player is handled by NextStep, so only check paths
        bool following = !(CurrentState == State.Chase && seesPlayer) && pathIndex < path.Count;
        CheckStuck(following);
    }

    void CheckStuck(bool trying)
    {
        if (!trying)
        {
            stuckTimer = 0f;
            stuckCheckPos = rb.position;
            if (pathIndex >= path.Count) unstickTries = 0;
            return;
        }
        stuckTimer += Time.fixedDeltaTime;
        if (stuckTimer < stuckTime) return;

        if (Vector2.Distance(rb.position, stuckCheckPos) < 0.15f) Unstick();
        stuckTimer = 0f;
        stuckCheckPos = rb.position;
    }

    void Unstick()
    {
        GridMap map = GridMap.Instance;
        unstickTries++;
        // Pushed off the walkable floor (out through a doorway or into a shelf): put it back
        if (!map.IsWalkable(rb.position))
        {
            Vector3 back = map.CellCenter(map.NearestWalkable(transform.position));
            rb.position = back;
            transform.position = back;
            rb.linearVelocity = Vector2.zero;
        }
        // First try: same destination. After that: somewhere else, so a queue of zombies spreads out.
        Vector3 goal = unstickTries <= 1 && path.Count > 0
            ? path[path.Count - 1]
            : map.RandomWalkableNear(transform.position, wanderRadius);
        if (unstickTries <= 1)
        {
            // Caught on a shelf corner: back to the middle of the tile, then on
            Vector3 cellCentre = map.CellCenter(map.NearestWalkable(transform.position));
            path = map.FindPath(cellCentre, goal);
            path.Insert(0, cellCentre);
        }
        else
        {
            path = map.FindPath(transform.position, goal);
        }
        pathIndex = 0;
        if (unstickTries > 1 && CurrentState == State.Investigate) SetState(State.Wander);
    }

    // Pushes towards the wanted speed with the same limited force as the player
    void Drive(Vector2 wanted, float maxSpeed)
    {
        wanted = Vector2.ClampMagnitude(wanted, maxSpeed);
        Vector2 force = (wanted - rb.linearVelocity) * rb.mass / Time.fixedDeltaTime;
        rb.AddForce(Vector2.ClampMagnitude(force, pushStrength));
    }

    // Zombies don't walk through each other: if one is too close, step aside.
    // Each one moves half the overlap, so together they end up just touching.
    Vector2 KeepApart(Vector2 pos, Vector2 move, GridMap map)
    {
        Vector2 push = Vector2.zero;
        foreach (Zombie other in all)
        {
            if (other == this) continue;
            Vector2 diff = pos - other.rb.position;
            float dist = diff.magnitude;
            if (dist >= personalSpace) continue;
            // Exactly on top of each other: pick a side so they can separate
            if (dist < 0.001f) diff = new Vector2(all.IndexOf(this) % 2 == 0 ? 1f : -1f, 0.3f);
            push += diff.normalized * (personalSpace - dist) * 0.5f;
        }
        if (push == Vector2.zero) return pos;

        // Never push harder than the zombie walks, so it always makes some progress.
        // Head-on in a narrow aisle it slides to one side and squeezes past instead of stopping.
        float limit = Mathf.Max(move.magnitude * 0.7f, 0.01f);
        if (move.sqrMagnitude > 0.000001f && Vector2.Dot(push, move) < 0f)
        {
            Vector2 side = new Vector2(-move.y, move.x).normalized * (all.IndexOf(this) % 2 == 0 ? 1f : -1f);
            push += side * push.magnitude;
        }
        push = Vector2.ClampMagnitude(push, limit);

        // Never get pushed into a shelf
        if (map.IsWalkable(pos + push)) return pos + push;
        if (map.IsWalkable(pos + new Vector2(push.x, 0f))) return pos + new Vector2(push.x, 0f);
        if (map.IsWalkable(pos + new Vector2(0f, push.y))) return pos + new Vector2(0f, push.y);
        return pos;
    }

    bool CanSeePlayer()
    {
        GridMap map = GridMap.Instance;
        Vector3 player = map.target.position;
        Vector2 toPlayer = player - transform.position;
        float dist = toPlayer.magnitude;
        if (dist > sightRange) return false;
        // Blind only when you're behind its back (unless you're right next to it)
        if (dist > closeSense && Vector2.Angle(-facing, toPlayer) < blindSpotAngle * 0.5f) return false;
        return map.HasLineOfSight(transform.position, player);
    }

    // Noise pulls zombies that are close enough to hear it
    void Hear(NoiseLevel level, Vector3 position)
    {
        if (CurrentState == State.Chase) return;
        if (Vector2.Distance(transform.position, position) > Noise.HearingRange(level)) return;
        GoTo(position, State.Investigate);
        // Turns towards the noise
        Vector2 toNoise = position - transform.position;
        if (toNoise.sqrMagnitude > 0.01f) facing = toNoise.normalized;
    }

    void GoTo(Vector3 target, State state)
    {
        path = GridMap.Instance.FindPath(transform.position, target);
        pathIndex = 0;
        SetState(state);
    }

    // After playtest: zombies come in on the left and only wandered near themselves,
    // so the player could hide on the right side for the whole game.
    // Now some wander spots are picked around the player: the horde slowly drifts your way
    // without knowing exactly where you are.
    void PickWanderSpot()
    {
        GridMap map = GridMap.Instance;
        bool hunt = map.target != null && Random.value < huntChance;
        Vector3 spot = hunt ? map.RandomWalkableNear(map.target.position, huntRadius)
                            : map.RandomWalkableNear(transform.position, wanderRadius);
        GoTo(spot, State.Wander);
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

    // Stay (not Enter) so a zombie still standing on the player hits again
    // after the invincibility from a life runs out
    void OnTriggerStay2D(Collider2D other)
    {
        Backpack bag = other.GetComponent<Backpack>();
        if (bag == null || GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

        if (bag.IsInvincible) return;
        if (bag.TryUseLife())
        {
            KnockBack(other.transform.position);
            return;
        }
        GameManager.Instance.Lose("A zombie got you!");
    }

    // Pushed away from the player and dazed for a moment
    void KnockBack(Vector3 from)
    {
        Vector2 away = ((Vector2)transform.position - (Vector2)from).normalized;
        if (away == Vector2.zero) away = Vector2.left;
        GridMap map = GridMap.Instance;
        for (float d = 1.5f; d > 0.2f; d -= 0.25f)
        {
            Vector2 target = (Vector2)transform.position + away * d;
            if (map == null || map.IsWalkable(target))
            {
                rb.position = target;
                transform.position = target;
                rb.linearVelocity = Vector2.zero;
                break;
            }
        }
        stunTimer = 1.5f;
        path.Clear();
        pathIndex = 0;
        SetState(State.Investigate);
    }
}
