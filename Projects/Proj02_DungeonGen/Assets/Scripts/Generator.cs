using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// This is the script that handles generation of dungeon for a single floor
public class Generator : MonoBehaviour
{
    public Vector2Int gridSize = new Vector2Int(40, 40);
    public float tileSize = 100f;   // FBX size is 100x100x100
    public List<DungeonTile> tiles; // Stores all tile options disregarding direction

    public DungeonTile stairDownTile; // Entrance from lower floor
    public DungeonTile stairUpTile;   // Exit to upper floor

    public GameObject baseFloorPrefab;

    private List<RotatedTiles> expandedTiles = new List<RotatedTiles>();
    private WFCNode[,] grid;    // Grid that stores individual cell/nodes
    private int currentFloorIndex;
    
    // Store exit stairs grid position so DungeonManager can query it
    private Vector2Int exitStairGridPos;
    public Vector2Int ExitStairGridPos => exitStairGridPos;

    // This function is called from Dungeon Manager to create generation for specific floor
    public void Generate(int floorIndex, Vector2Int entrancePos) 
    {
        currentFloorIndex = floorIndex;

        // Tile option & Grid
        BuildExpandedTilesList();
        IntializeGrid();

        // Pre-collapse Entrance Stairs at entrancePos
        if (stairDownTile != null)
        {
            PreCollapseCell(entrancePos, stairDownTile);
        }

        // Select Exit Stair position (randomized far cell) & pre-collapse
        exitStairGridPos = GetRandomExitPos(entrancePos);
        if (stairUpTile != null)
        {
            PreCollapseCell(exitStairGridPos, stairUpTile);
        }

        // Run full WFC solver & instantiate geometry
        GenerateDungeon();
    }

    // Rotate Default Tile set 'tiles' and get all rotated tiles into all tile choices
    void BuildExpandedTilesList()
    {
        expandedTiles.Clear();

        foreach(DungeonTile tile in tiles)
        {
            // Floor tiles and traps do not need rotation because their side placements are symmetric
            if(tile.north == tile.east && tile.east == tile.south && tile.south == tile.west)
            {
                expandedTiles.Add(new RotatedTiles(tile, 0));   // Add without rotation
            }
            else
            {
                // Generate 4 variation tiles from this tile - 0 degrees, 90, 180, and 270 degrees rotation
                for(int r = 0; r < 4; r++)
                {
                    expandedTiles.Add(new RotatedTiles(tile, r));
                }
            }
        }
    }

    // Initialize Grid with individual node components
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

    // Used to precollapse determined tile before running WFC
    void PreCollapseCell(Vector2Int pos, DungeonTile targetTile)
    {
        if(!IsValidGridPos(pos) || targetTile == null) return;

        WFCNode node = grid[pos.x, pos.y];

        // Find matching rotated variant that uses the specified target SO
        RotatedTiles targetOption = node.possibleTiles.FirstOrDefault(tile => tile.baseTile == targetTile);

        if(targetOption.baseTile != null)
        {
            node.collapsedTile = targetOption;
            node.possibleTiles = new List<RotatedTiles> { targetOption };
            PropagateConstraints(node);
        }
        else
        {
            Debug.LogError($"Tile {targetTile.name} is missing from the tiles list on Floor {currentFloorIndex}!");
        }
    }

    // Helper to calculate exit stairs position away from entrance
    Vector2Int GetRandomExitPos(Vector2Int entrance)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        float minDistance = gridSize.x * 0.5f; // At least half map distance away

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
        
        return new Vector2Int(gridSize.x - 2, gridSize.y - 2); // Default fallback
    }

    // Check whether dungeon has been fully determined, if not, continue determining state of each node
    void GenerateDungeon()
    {
        while(!IsFullyCollapsed()) {
            WFCNode node = GetLowestEntropyNode();
            if(node == null) break;

            CollapseNode(node);
            PropagateConstraints(node);
        }

        SpawnPrefabs();

        // Could spawn Pillars on corner and ceiling on top here
    }

    // Returns the node with lowest entropy; if entropy is the same, returns one random tile
    WFCNode GetLowestEntropyNode()
    {
        List<WFCNode> uncollapsed = new List<WFCNode>();

        // Get uncollapsed node from grid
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

        // Sum weights from the underlying baseTile scriptable object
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

        int targetOppositeDir = (dirIndex + 2) % 4; // Opposite direction side index

        foreach (RotatedTiles targetOption in target.possibleTiles)
        {
            bool isCompatible = false;

            foreach (RotatedTiles sourceOption in source.possibleTiles)
            {
                // Compare socket in specified direction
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

                // Always spawn the base floor layer so no cell has empty gaps
                if (baseFloorPrefab != null)
                {
                    Instantiate(baseFloorPrefab, nodeCenter, Quaternion.identity, transform);
                }

                // Spawn whichever tile WFC collapsed at this cell
                WFCNode node = grid[x, y];
                if (node.collapsedTile != null)
                {
                    RotatedTiles tile = node.collapsedTile;
                    DungeonTile baseTile = tile.baseTile;

                    // Don't spawn a redundant floor on top if WFC chose a floor tile
                    if (baseTile.prefab == baseFloorPrefab) continue;

                    if (baseTile.prefab != null)
                    {
                        // Apply each tile's unique vertical offset stored in its ScriptableObject
                        Vector3 spawnPos = nodeCenter + new Vector3(0, baseTile.spawnYOffset, 0);
                        Quaternion rotation = Quaternion.Euler(0, tile.rotation * 90f, 0);

                        Instantiate(baseTile.prefab, spawnPos, rotation, transform);
                    }
                }
            }
        }
    }
}