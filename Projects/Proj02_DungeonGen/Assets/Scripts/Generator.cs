using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class Generator : MonoBehaviour
{
    public Vector2Int gridSize = new Vector2Int(10, 10); 
    public float tileSize = 30f;   // Total world width/length of ONE 3x3 room prefab
    public List<DungeonTile> tiles; // Contains Room SOs 

    public GameObject stairDownPrefab; 
    public GameObject stairUpPrefab;  

    private List<RotatedTiles> expandedTiles = new List<RotatedTiles>();
    private WFCNode[,] grid;
    private int currentFloorIndex;
    
    private Vector2Int exitStairGridPos;
    public Vector2Int ExitStairGridPos => exitStairGridPos;

    public void Generate(int floorIndex, Vector2Int entrancePos) 
    {
        currentFloorIndex = floorIndex;

        BuildExpandedTilesList();
        IntializeGrid();

        GenerateDungeon();

        // Replace entrance and exit rooms
        PlaceStairsPostWFC(entrancePos, stairDownPrefab);
        
        exitStairGridPos = GetRandomExitPos(entrancePos);
        PlaceStairsPostWFC(exitStairGridPos, stairUpPrefab);
    }

    void BuildExpandedTilesList()
    {
        expandedTiles.Clear();

        foreach(DungeonTile tile in tiles)
        {
            if (tile == null) continue;

            // Check for symmetry - if symmetric don't need to add varients 
            if(tile.north == tile.east && tile.east == tile.south && tile.south == tile.west)
            {
                expandedTiles.Add(new RotatedTiles(tile, 0));
            }
            else
            {
                for(int r = 0; r < 4; r++)
                {
                    expandedTiles.Add(new RotatedTiles(tile, r));
                }
            }
        }
    }

    void IntializeGrid()
    {
        grid = new WFCNode[gridSize.x, gridSize.y];
        for(int x = 0; x < gridSize.x; x++)
        {
            for(int y = 0; y < gridSize.y; y++)
            {
                grid[x,y] = new WFCNode(new Vector2Int(x, y), expandedTiles);
            }
        }
    }

    Vector2Int GetRandomExitPos(Vector2Int entrance)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        float minDistance = gridSize.x * 0.5f;

        for(int x = 0; x < gridSize.x; x++)
        {
            for(int y = 0; y < gridSize.y; y++)
            {
                Vector2Int candidatePos = new Vector2Int(x, y);
                if (Vector2Int.Distance(candidatePos, entrance) >= minDistance)
                {
                    candidates.Add(candidatePos);
                }
            }
        }

        if (candidates.Count > 0)
            return candidates[Random.Range(0, candidates.Count)];
        
        return new Vector2Int(gridSize.x - 1, gridSize.y - 1);
    }

    void GenerateDungeon()
    {
        while(!IsFullyCollapsed()) {
            WFCNode node = GetLowestEntropyNode();
            if(node == null) break;

            CollapseNode(node);
            PropagateConstraints(node);
        }

        SpawnPrefabs();
    }

    WFCNode GetLowestEntropyNode()
    {
        List<WFCNode> uncollapsed = new List<WFCNode>();

        for(int x = 0; x < gridSize.x; x++)
        {
            for(int y = 0; y < gridSize.y; y++)
            {
                if(!grid[x,y].IsCollapsed && grid[x,y].Entropy > 0)
                {
                    uncollapsed.Add(grid[x,y]);
                }
            }
        } 

        if(uncollapsed.Count == 0) return null;

        uncollapsed.Sort((a, b) => a.Entropy.CompareTo(b.Entropy));
        int lowestEntropy = uncollapsed[0].Entropy;
        List<WFCNode> choices = uncollapsed.FindAll(c => c.Entropy == lowestEntropy);

        return choices[Random.Range(0, choices.Count)];
    }

    void CollapseNode(WFCNode node)
    {
        if(node.possibleTiles.Count == 0)
        {
            Debug.LogError($"Contradiction at {node.gridPosition} on Floor {currentFloorIndex}");
            return;
        }

        int totalWeight = node.possibleTiles.Sum(tile => tile.baseTile.weight);
        int roll = Random.Range(0, totalWeight);
        int currentWeight = 0;

        foreach(RotatedTiles tile in node.possibleTiles)
        {
            currentWeight += tile.baseTile.weight;
            if(roll < currentWeight)
            {
                node.collapsedTile = tile;
                node.possibleTiles = new List<RotatedTiles> {tile};
                break;
            }
        }
    }

    void PropagateConstraints(WFCNode startNode)
    {
        Queue<WFCNode> queue = new Queue<WFCNode>();
        queue.Enqueue(startNode);

        Vector2Int[] directions = {Vector2Int.up, Vector2Int.left, Vector2Int.down, Vector2Int.right};

        while(queue.Count > 0)
        {
            WFCNode current = queue.Dequeue();

            for(int dirIndex = 0; dirIndex < directions.Length; dirIndex++)
            {
                Vector2Int dir = directions[dirIndex];
                Vector2Int neighborPos = current.gridPosition + dir;

                if(IsValidGridPos(neighborPos))
                {
                    WFCNode neighbor = grid[neighborPos.x, neighborPos.y];
                    if(neighbor.IsCollapsed) continue;

                    bool reduced = ConstrainNeighbor(current, neighbor, dirIndex);
                    if(reduced)
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }
        }
    }

    bool ConstrainNeighbor(WFCNode source, WFCNode target, int dirIndex)
    {
        bool changed = false;
        List<RotatedTiles> invalidTiles = new List<RotatedTiles>();

        int targetOppositeDir = (dirIndex + 2) % 4;

        foreach (RotatedTiles targetOption in target.possibleTiles)
        {
            bool isCompatible = false;

            foreach (RotatedTiles sourceOption in source.possibleTiles)
            {
                if (sourceOption.GetTileType(dirIndex) == targetOption.GetTileType(targetOppositeDir))
                {
                    isCompatible = true;
                    break;
                }
            }

            if (!isCompatible)
            {
                invalidTiles.Add(targetOption);
                changed = true;
            }
        }

        foreach (RotatedTiles option in invalidTiles)
        {
            target.possibleTiles.Remove(option);
        }

        return changed;
    }

    bool IsValidGridPos(Vector2Int pos)
    {
        return pos.x >=0 && pos.x < gridSize.x && pos.y >=0 && pos.y < gridSize.y;
    }

    bool IsFullyCollapsed()
    {
        for (int x = 0; x < gridSize.x; x++)
            for (int y = 0; y < gridSize.y; y++)
                if (!grid[x, y].IsCollapsed)
                {
                    return false;
                } 
        return true;
    }

    void SpawnPrefabs()
    {
        float halfTile = tileSize * 0.5f;

        for (int x = 0; x < gridSize.x; x++)
        {
            for (int y = 0; y < gridSize.y; y++)
            {
                Vector3 nodeCenter = transform.position + new Vector3((x * tileSize) + halfTile, 0, (y * tileSize) + halfTile);

                WFCNode node = grid[x, y];
                if (node != null && node.collapsedTile != null)
                {
                    RotatedTiles tile = node.collapsedTile;
                    DungeonTile baseTile = tile.baseTile;

                    if (baseTile != null && baseTile.prefab != null)
                    {
                        Vector3 spawnPos = nodeCenter + new Vector3(0, baseTile.spawnYOffset, 0);
                        Quaternion rotation = Quaternion.Euler(0, tile.rotation * 90f, 0);

                        GameObject roomInstance = Instantiate(baseTile.prefab, spawnPos, rotation, transform);
                        roomInstance.name = $"Room Location: {x}_{y}";
                    }
                }
            }
        }
    }

    void PlaceStairsPostWFC(Vector2Int pos, GameObject stairPrefab)
    {
        if (stairPrefab == null || !IsValidGridPos(pos)) return;

        // Find existing room object at this coordinate
        Transform existingRoom = transform.Find($"Possible Location: {pos.x}_{pos.y}");
        if (existingRoom != null)
        {
            Vector3 posToUse = existingRoom.position;
            Quaternion rotToUse = existingRoom.rotation;

            DestroyImmediate(existingRoom.gameObject);

            GameObject stairObj = Instantiate(stairPrefab, posToUse, rotToUse, transform);
            stairObj.name = $"Stair Position: {pos.x}_{pos.y}";
        }
    }

    public Vector3 GetWorldPositionOfCell(Vector2Int gridPos)
    {
        float halfTile = tileSize * 0.5f;
        return transform.position + new Vector3(
            (gridPos.x * tileSize) + halfTile, 
            1.0f, // +1.0f Y-offset prevents clipping into floor collider
            (gridPos.y * tileSize) + halfTile
        );
    }
}