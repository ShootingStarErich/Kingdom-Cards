using System.Collections.Generic;
using UnityEngine;

public class HexGridGenerator : MonoBehaviour
{
    [Header("Spielfeld Einstellungen")]
    public GameObject hexTilePrefab;
    [Tooltip("Radius in Ringen um die Mitte (3 = 37 Felder, 4 = 61 Felder)")]
    public int gridRadius = 3;
    [Tooltip("Zusätzlicher kleiner Abstand zwischen den Feldern (z. B. 0.05)")]
    public float tileGap = 0.05f;

    [Header("Generierte Daten (werden automatisch gefüllt)")]
    public List<HexTile> allTiles = new List<HexTile>();
    public HexTile CenterTile { get; private set; }

    public void GenerateGrid()
    {
        // Alte Felder löschen, falls neu generiert wird
        foreach (HexTile oldTile in allTiles)
        {
            if (oldTile != null) Destroy(oldTile.gameObject);
        }
        allTiles.Clear();
        CenterTile = null;

        if (hexTilePrefab == null)
        {
            Debug.LogError("HexGridGenerator: Kein Hex Tile Prefab zugewiesen!");
            return;
        }

        // Größe des Sechsecks automatisch aus dem Prefab ermitteln
        float hexRadius = CalculateHexRadius();
        float stepX = Mathf.Sqrt(3f) * hexRadius + tileGap;
        float stepZ = 1.5f * hexRadius + tileGap;

        Dictionary<Vector2Int, HexTile> coordMap = new Dictionary<Vector2Int, HexTile>();

        // Sechseckiges Spielfeld über axiale Koordinaten (q, r) erzeugen
        for (int q = -gridRadius; q <= gridRadius; q++)
        {
            int rMin = Mathf.Max(-gridRadius, -q - gridRadius);
            int rMax = Mathf.Min(gridRadius, -q + gridRadius);

            for (int r = rMin; r <= rMax; r++)
            {
                float posX = stepX * (q + r * 0.5f);
                float posZ = stepZ * r;
                Vector3 worldPos = transform.position + new Vector3(posX, 0f, posZ);

                GameObject tileObj = Instantiate(hexTilePrefab, worldPos, Quaternion.identity, transform);
                tileObj.name = $"HexTile_{q}_{r}";

                HexTile tile = tileObj.GetComponent<HexTile>();
                if (tile == null) tile = tileObj.AddComponent<HexTile>();

                // Sicherstellen, dass ein Collider für Mausklicks vorhanden ist
                if (tileObj.GetComponentInChildren<Collider>() == null)
                {
                    tileObj.AddComponent<BoxCollider>();
                }

                allTiles.Add(tile);
                coordMap[new Vector2Int(q, r)] = tile;

                if (q == 0 && r == 0)
                {
                    CenterTile = tile;
                }
            }
        }

        // Alle 6 Nachbarn pro Sechseck verbinden (wichtig für Bewegung & Gegner-Spawn am Rand)
        Vector2Int[] axialDirections = new Vector2Int[]
        {
            new Vector2Int(1, 0),
            new Vector2Int(1, -1),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
            new Vector2Int(-1, 1),
            new Vector2Int(0, 1)
        };

        foreach (var entry in coordMap)
        {
            Vector2Int coord = entry.Key;
            HexTile tile = entry.Value;
            tile.neighbors.Clear();

            foreach (Vector2Int dir in axialDirections)
            {
                if (coordMap.TryGetValue(coord + dir, out HexTile neighbor))
                {
                    tile.neighbors.Add(neighbor);
                }
            }
        }
    }

    private float CalculateHexRadius()
    {
        Renderer rend = hexTilePrefab.GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            float maxExtent = Mathf.Max(rend.bounds.extents.x, rend.bounds.extents.z);
            if (maxExtent > 0.05f) return maxExtent;
        }
        return 1f;
    }
}