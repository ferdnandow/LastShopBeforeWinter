using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Put this on solid decorations (like the checkouts) that have a BoxCollider2D.
// GridMap then treats the tiles under them as blocked, so zombies walk around
// them instead of getting stuck, and items never spawn on them.
[RequireComponent(typeof(BoxCollider2D))]
public class MapBlocker : MonoBehaviour
{
    public IEnumerable<Vector3Int> CoveredCells(Tilemap map)
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        Vector2 scale = transform.lossyScale;
        Vector2 center = (Vector2)transform.position + Vector2.Scale(box.offset, scale);
        Vector2 half = Vector2.Scale(box.size, scale) / 2f + new Vector2(0.25f, 0.25f);

        Vector3Int min = map.WorldToCell(center - half);
        Vector3Int max = map.WorldToCell(center + half);
        for (int x = min.x; x <= max.x; x++)
        {
            for (int y = min.y; y <= max.y; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                Vector2 c = map.GetCellCenterWorld(cell);
                if (Mathf.Abs(c.x - center.x) <= half.x && Mathf.Abs(c.y - center.y) <= half.y)
                {
                    yield return cell;
                }
            }
        }
    }
}
