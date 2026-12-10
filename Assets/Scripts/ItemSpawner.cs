using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Spawns the shop items over time at random free floor tiles.
// Common and rare items appear a few at a time anywhere.
// Very rare items appear later, only in the dangerous area near the zombie door.
public class ItemSpawner : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public Item prefab;
        public int count = 1;
    }

    [Header("Map")]
    public Tilemap floor;
    public Tilemap walls;
    public Transform zombieDoor;
    public Transform exit;
    public Transform player;

    [Header("Items (CA1 counts)")]
    public List<Entry> items = new List<Entry>();

    [Header("Traps")]
    public CanTrap canPrefab;
    public int cansAtStart = 6;

    [Header("Timing")]
    public int itemsAtStart = 6;
    public float minInterval = 6f;
    public float maxInterval = 12f;
    [Tooltip("Seconds after the start when each very rare item appears")]
    public float[] veryRareTimes = { 40f, 100f, 160f };

    [Header("Extra energy drinks (after playtest: game was too hard)")]
    public Item energyDrink;
    public float energyDrinkEvery = 15f;   // a new one every 15 s...
    public int maxEnergyDrinksOnMap = 3;   // ...while there are fewer than 3 on the map
    private readonly List<GameObject> drinks = new List<GameObject>();

    [Header("Placement")]
    public float dangerRadius = 9f;        // very rare items: this close to the zombie door
    public float minDistanceFromPlayer = 3f;
    public float minDistanceFromExit = 2f;

    private readonly List<Vector3> freeCells = new List<Vector3>();
    private readonly HashSet<Vector3> usedCells = new HashSet<Vector3>();

    void Start()
    {
        FindFreeCells();

        List<Item> normal = new List<Item>();
        List<Item> veryRare = new List<Item>();
        foreach (Entry e in items)
        {
            if (e.prefab == null) continue;
            for (int i = 0; i < e.count; i++)
            {
                if (e.prefab.rarity == Rarity.VeryRare) veryRare.Add(e.prefab);
                else normal.Add(e.prefab);
            }
        }
        Shuffle(normal);
        Shuffle(veryRare);

        // Empty cans on the floor (CA1 traps)
        if (canPrefab != null)
        {
            for (int i = 0; i < cansAtStart; i++)
            {
                Vector3? cell = PickCell(false);
                if (cell == null) break;
                usedCells.Add(cell.Value);
                Instantiate(canPrefab, cell.Value, Quaternion.identity, transform);
            }
        }

        StartCoroutine(SpawnNormal(normal));
        if (energyDrink != null) StartCoroutine(SpawnEnergyDrinks());
        StartCoroutine(SpawnVeryRare(veryRare));
    }

    IEnumerator SpawnNormal(List<Item> pool)
    {
        int i = 0;
        for (; i < itemsAtStart && i < pool.Count; i++)
        {
            Spawn(pool[i], false);
        }
        for (; i < pool.Count; i++)
        {
            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));
            Spawn(pool[i], false);
        }
    }

    IEnumerator SpawnVeryRare(List<Item> pool)
    {
        float elapsed = 0f;
        for (int i = 0; i < pool.Count; i++)
        {
            float time = i < veryRareTimes.Length ? veryRareTimes[i] : elapsed + maxInterval;
            yield return new WaitForSeconds(Mathf.Max(0f, time - elapsed));
            elapsed = time;
            Spawn(pool[i], true);
            Debug.Log("Something valuable appeared near the zombie door: " + pool[i].itemName);
            HudMessage.Show("Something valuable appeared near the zombie door...", HudMessage.Gold);
        }
    }

    IEnumerator SpawnEnergyDrinks()
    {
        while (true)
        {
            yield return new WaitForSeconds(energyDrinkEvery);
            drinks.RemoveAll(d => d == null);
            if (drinks.Count < maxEnergyDrinksOnMap)
            {
                Item drink = Spawn(energyDrink, false);
                if (drink != null) drinks.Add(drink.gameObject);
            }
        }
    }

    Item Spawn(Item prefab, bool dangerous)
    {
        Vector3? cell = PickCell(dangerous);
        if (cell == null)
        {
            Debug.LogWarning("No free tile for " + prefab.itemName);
            return null;
        }
        usedCells.Add(cell.Value);
        Item item = Instantiate(prefab, cell.Value, Quaternion.identity, transform);
        if (prefab == energyDrink) drinks.Add(item.gameObject);
        return item;
    }

    Vector3? PickCell(bool dangerous)
    {
        List<Vector3> options = new List<Vector3>();
        foreach (Vector3 c in freeCells)
        {
            if (usedCells.Contains(c)) continue;
            if (player != null && Vector2.Distance(c, player.position) < minDistanceFromPlayer) continue;
            if (exit != null && Vector2.Distance(c, exit.position) < minDistanceFromExit) continue;

            // Very rare items only in the danger zone. Other items can be anywhere.
            bool nearDoor = zombieDoor != null && Vector2.Distance(c, zombieDoor.position) <= dangerRadius;
            if (dangerous && !nearDoor) continue;

            options.Add(c);
        }
        if (options.Count == 0) return null;
        return options[Random.Range(0, options.Count)];
    }

    // Every floor tile with no shelf on it is a place where an item can appear
    void FindFreeCells()
    {
        freeCells.Clear();
        BoundsInt bounds = floor.cellBounds;
        foreach (Vector3Int pos in bounds.allPositionsWithin)
        {
            if (!floor.HasTile(pos)) continue;
            // Shelf tiles have a collider, floor tiles don't
            Tile tile = floor.GetTile(pos) as Tile;
            if (tile != null && tile.colliderType != Tile.ColliderType.None) continue;
            if (walls != null && walls.HasTile(walls.WorldToCell(floor.GetCellCenterWorld(pos)))) continue;
            freeCells.Add(floor.GetCellCenterWorld(pos));
        }
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
