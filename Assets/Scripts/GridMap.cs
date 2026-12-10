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
}
