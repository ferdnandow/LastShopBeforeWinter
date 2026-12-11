using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Our own pathfinding (no NavMesh, no external packages).
// Every floor tile without a shelf is walkable. A few times per second we run a
// breadth-first search from the player's tile, which gives every tile its
// distance to the player. A zombie just walks to the neighbour tile with the
// smallest distance, so all zombies share one search.
public class GridMap : MonoBehaviour
{
    public static GridMap Instance { get; private set; }

    public Tilemap floor;
    public Transform target;              // the player
    public float refreshRate = 0.25f;     // seconds between searches

    private readonly HashSet<Vector3Int> walkable = new HashSet<Vector3Int>();
    private readonly List<Vector3Int> walkableList = new List<Vector3Int>();
    private readonly Dictionary<Vector3Int, int> distance = new Dictionary<Vector3Int, int>();
    private readonly Queue<Vector3Int> queue = new Queue<Vector3Int>();
    private float timer;

    private static readonly Vector3Int[] Directions =
    {
        Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right
    };

    void Awake()
    {
        Instance = this;
        foreach (Vector3Int pos in floor.cellBounds.allPositionsWithin)
        {
            if (!floor.HasTile(pos)) continue;
            Tile tile = floor.GetTile(pos) as Tile;
            if (tile != null && tile.colliderType != Tile.ColliderType.None) continue; // shelf
            walkable.Add(pos);
            walkableList.Add(pos);
        }

        // Solid decorations (checkouts) block their tiles too
        foreach (MapBlocker blocker in FindObjectsByType<MapBlocker>(FindObjectsSortMode.None))
        {
            foreach (Vector3Int cell in blocker.CoveredCells(floor))
            {
                walkable.Remove(cell);
                walkableList.Remove(cell);
            }
        }
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer = refreshRate;
            Search();
        }
    }

    void Search()
    {
        distance.Clear();
        queue.Clear();
        if (target == null) return;

        Vector3Int start = NearestWalkable(target.position);
        distance[start] = 0;
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            Vector3Int cell = queue.Dequeue();
            foreach (Vector3Int dir in Directions)
            {
                Vector3Int next = cell + dir;
                if (!walkable.Contains(next) || distance.ContainsKey(next)) continue;
                distance[next] = distance[cell] + 1;
                queue.Enqueue(next);
            }
        }
    }

    // Where a zombie standing at 'from' should walk next
    public Vector3 NextStep(Vector3 from)
    {
        Vector3Int cell = NearestWalkable(from);
        if (!distance.TryGetValue(cell, out int best)) return CellCenter(cell);

        Vector3Int bestCell = cell;
        foreach (Vector3Int dir in Directions)
        {
            Vector3Int next = cell + dir;
            if (distance.TryGetValue(next, out int d) && d < best)
            {
                best = d;
                bestCell = next;
            }
        }
        return CellCenter(bestCell);
    }

    public bool SameCellAsTarget(Vector3 from)
    {
        return target != null && NearestWalkable(from) == NearestWalkable(target.position);
    }

    public Vector3 CellCenter(Vector3Int cell)
    {
        return floor.GetCellCenterWorld(cell);
    }

    public Vector3Int NearestWalkable(Vector3 worldPos)
    {
        Vector3Int cell = floor.WorldToCell(worldPos);
        if (walkable.Contains(cell)) return cell;

        // Standing on the edge of a shelf or outside the map: use the closest walkable tile
        Vector3Int best = cell;
        float bestDist = float.MaxValue;
        foreach (Vector3Int c in walkable)
        {
            float d = Vector2.Distance(CellCenter(c), worldPos);
            if (d < bestDist)
            {
                bestDist = d;
                best = c;
            }
        }
        return best;
    }

    public bool IsWalkable(Vector3 worldPos)
    {
        return walkable.Contains(floor.WorldToCell(worldPos));
    }

    // True if a body this wide (radius) can walk in a straight line from a to b
    // without touching a shelf. Checks the centre line and both edges.
    public bool HasClearWay(Vector3 a, Vector3 b, float radius)
    {
        Vector2 dir = ((Vector2)(b - a)).normalized;
        Vector2 side = new Vector2(-dir.y, dir.x) * radius;
        Vector2 ahead = dir * radius;
        return IsLineWalkable(a, (Vector2)b + ahead)
            && IsLineWalkable((Vector2)a + side, (Vector2)b + side + ahead)
            && IsLineWalkable((Vector2)a - side, (Vector2)b - side + ahead);
    }

    bool IsLineWalkable(Vector2 a, Vector2 b)
    {
        float d = Vector2.Distance(a, b);
        int steps = Mathf.Max(1, Mathf.CeilToInt(d / 0.15f));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, (float)i / steps);
            if (!walkable.Contains(floor.WorldToCell(p))) return false;
        }
        return true;
    }

    // True if nothing blocks the straight line between a and b (shelves block sight)
    public bool HasLineOfSight(Vector3 a, Vector3 b)
    {
        float d = Vector2.Distance(a, b);
        int steps = Mathf.CeilToInt(d / 0.2f);
        for (int i = 1; i < steps; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, (float)i / steps);
            if (!walkable.Contains(floor.WorldToCell(p))) return false;
        }
        return true;
    }

    // Shortest walk from one point to another, as a list of tile centres
    public List<Vector3> FindPath(Vector3 fromWorld, Vector3 toWorld)
    {
        List<Vector3> path = new List<Vector3>();
        Vector3Int start = NearestWalkable(fromWorld);
        Vector3Int goal = NearestWalkable(toWorld);

        Dictionary<Vector3Int, Vector3Int> cameFrom = new Dictionary<Vector3Int, Vector3Int>();
        Queue<Vector3Int> open = new Queue<Vector3Int>();
        cameFrom[start] = start;
        open.Enqueue(start);

        while (open.Count > 0)
        {
            Vector3Int cell = open.Dequeue();
            if (cell == goal) break;
            foreach (Vector3Int dir in Directions)
            {
                Vector3Int next = cell + dir;
                if (!walkable.Contains(next) || cameFrom.ContainsKey(next)) continue;
                cameFrom[next] = cell;
                open.Enqueue(next);
            }
        }

        if (!cameFrom.ContainsKey(goal)) return path;
        for (Vector3Int c = goal; c != start; c = cameFrom[c])
        {
            path.Add(CellCenter(c));
        }
        path.Reverse();
        return path;
    }

    // A random walkable tile not too far from a point (for wandering)
    public Vector3 RandomWalkableNear(Vector3 worldPos, float radius)
    {
        for (int tries = 0; tries < 30; tries++)
        {
            Vector3Int c = walkableList[Random.Range(0, walkableList.Count)];
            if (Vector2.Distance(CellCenter(c), worldPos) <= radius) return CellCenter(c);
        }
        return CellCenter(NearestWalkable(worldPos));
    }
}
