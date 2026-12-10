using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using System.Linq;

public class Generator : MonoBehaviour
{
    public Vector2Int gridSize = new Vector2Int(32, 32); 
    public float tileSize = 30f;   // Total world width/length of ONE 3x3 room prefab
    public List<DungeonTile> tiles; // Contains Room SOs 

    private List<RotatedTiles> expandedTiles = new List<RotatedTiles>();
    private WFCNode[,] grid;
    public int currentFloorIndex = 1;
    public string goalRoomName = "Retrieve Treasure_10";
    private bool isStairCase = false;
    private int coreRoomIndex = 0;

    // -- These were eventually not used as prop placement was not handled
    public GameObject stairDownPrefab; 
    public GameObject stairUpPrefab;  
    private Vector2Int exitStairGridPos;
    public Vector2Int ExitStairGridPos => exitStairGridPos;
    // --

    public MissionGraph missionGraph;
    public int minFillerRooms = 1;
    public int maxFillerRooms = 2;
    public int bonusSideRooms = 2;

    private FloorLayoutBuilder layoutBuilder;

    public PlayerController player;

    void Start()
    {
        GenerateFromMissionGraph(new Vector2Int(gridSize.x / 2, 2));   
    }

    void Update()
    {
        if(isStairCase || player == null || layoutBuilder == null) return;

        // press Enter to cycle through MissionGraph rooms for debug purpose
        if (Keyboard.current != null &&
            (Keyboard.current.enterKey.wasPressedThisFrame))
        {
            TeleportToNextCoreRoom();
        }

        GetPlayerLocation(out FloorLayoutBuilder.RuntimeRoom currentRoom);
        if (currentRoom != null &&
            string.Equals(currentRoom.name, goalRoomName, System.StringComparison.OrdinalIgnoreCase))
        {
            AdvanceToNextFloor();
        }
    }

    public void GenerateFromMissionGraph(Vector2Int entrancePos)
    {
        ClearDungeon();
        layoutBuilder = new FloorLayoutBuilder(gridSize, minFillerRooms, maxFillerRooms, bonusSideRooms);

        // Attempt generating layout for 30 times
        bool layoutSuccess = false;
        for(int attempt = 0; attempt < 30; attempt++)
        {
            if(layoutBuilder.BuildLayout(missionGraph, entrancePos))
            {
                layoutSuccess = true;
                // Display status on console
                Debug.Log($"Layout build success on attempt {attempt + 1} with a total of {layoutBuilder.AllRooms.Count} rooms.");
                break;
            }
        }

        if(!layoutSuccess)
        {
            Debug.LogWarning("Failed to place all rooms. Increase grid size");
            return;
        }

        // Locally build with WFC according to the layout
        InitializeConstrainedGrid();    // Populate potential tile candidates to each node on Grid
        GenerateDungeon();              // Perform WFC locally and designate tiles 
        SpawnPlayerInStartRoom();
    }

    private void InitializeConstrainedGrid()
    {
        // Build rotated tile pool
        BuildExpandedTilesList();

        grid = new WFCNode[gridSize.x, gridSize.y];

        // Direction order matching tile sockets
        Vector2Int[] sideOffsets =
        {
            new Vector2Int(0, 1),   // 0: North
            new Vector2Int(-1, 0),  // 1: West
            new Vector2Int(0, -1),  // 2: South
            new Vector2Int(1, 0)    // 3: East
        };

        // For each cell/node, check what tile is needed
        for(int x = 0; x < gridSize.x; x++)
        {
            for(int y = 0; y < gridSize.y; y++)
            {
                Vector2Int pos = new Vector2Int(x,y);
                TileType[] requiredSides = new TileType[4];

                for(int side = 0; side < 4; side++)
                {
                    requiredSides[side] = GetRequiredEdgeType(layoutBuilder, pos, pos + sideOffsets[side]);
                }

                // Filter rotated tiles - it should match all 4 required edge sockets
                List<RotatedTiles> validTiles = new List<RotatedTiles>();
                foreach(RotatedTiles candidate in expandedTiles)
                {
                    if(candidate.GetTileType(0) == requiredSides[0] &&
                       candidate.GetTileType(1) == requiredSides[1] &&
                       candidate.GetTileType(2) == requiredSides[2] &&
                       candidate.GetTileType(3) == requiredSides[3])
                    {
                        validTiles.Add(candidate);
                    }
                }

                if(validTiles.Count == 0)
                {
                    Debug.LogWarning($"No tile prefab matches required sockets at position ({x}, {y})." + 
                                    $"Required Tile: N = {requiredSides[0]}, W = {requiredSides[1]}, S = {requiredSides[2]}, E = {requiredSides[3]}");
                }

                grid[x, y] = new WFCNode(pos, validTiles);
            } 
        }
    }

    // Dependent on room ID, position's tile type is defined
    private TileType GetRequiredEdgeType(FloorLayoutBuilder layout, Vector2Int pos, Vector2Int neighborPos)
    {
        int cellVal = layout.RoomGrid[pos.x, pos.y];

        // Out of bounds neighbors act as void space
        if(neighborPos.x < 0 || neighborPos.y < 0 || neighborPos.x >= gridSize.x || neighborPos.y >= gridSize.y)
        {
            return cellVal == 0 ? TileType.EMPTY : TileType.WALL;
        }

        int neighborVal = layout.RoomGrid[neighborPos.x, neighborPos.y];

        // If empty void - connects to other void cell as EMPTY 
        if(cellVal == 0)
        {
            return TileType.EMPTY;
        }

        // If room or corridor cell touching empty void 
        if(neighborVal == 0)
        {
            return TileType.WALL;
        }

        // Two cells inside the same room 
        if(cellVal > 0 && cellVal == neighborVal)
        {
            return TileType.FLOOR;
        }

        // Doorway edge
        if(layout.HasDoorwayBetween(pos, neighborPos))
        {
            return TileType.CONNECTOR;
        }

        // Corridor to corridor link (if that happens)
        if(cellVal == -1 && neighborVal == -1 && layout.HasCorridorBetween(pos, neighborPos))
        {
            return TileType.CONNECTOR;
        }

        // Unconnected room to room or corridor brushing past unrelated room 
        return TileType.WALL;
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
                TileType sourceEdge = sourceOption.GetTileType(dirIndex);
                TileType targetEdge = targetOption.GetTileType(targetOppositeDir);

                // Allow wall to sit next to empty space
                bool isMatch = (sourceEdge == targetEdge) || 
                (sourceEdge == TileType.WALL && targetEdge == TileType.EMPTY) || 
                (sourceEdge == TileType.EMPTY && targetEdge == TileType.WALL);

                if(isMatch)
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

    private void ClearDungeon()
    {
        for(int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
    }

    private void SpawnPlayerInStartRoom()
    {
        if (player == null || layoutBuilder == null || layoutBuilder.AllRooms.Count == 0)
            return;

        coreRoomIndex = 0;
        TeleportToRoom(layoutBuilder.AllRooms[0]);
    }

    private void TeleportToRoom(FloorLayoutBuilder.RuntimeRoom targetRoom)
    {
        if (player == null || targetRoom == null) return;

        Vector3 spawnWorldPos = transform.position + new Vector3(
            targetRoom.bounds.center.x * tileSize,
            1.0f,
            targetRoom.bounds.center.y * tileSize
        );

        player.TeleportTo(spawnWorldPos);
    }

    public void TeleportToNextCoreRoom()    // For debug purposes to cut down traversing time
    {
        if (layoutBuilder == null || missionGraph == null || missionGraph.nodes.Count == 0)
            return;

        int coreCount = Mathf.Min(missionGraph.nodes.Count, layoutBuilder.AllRooms.Count);
        coreRoomIndex = (coreRoomIndex + 1) % coreCount;

        FloorLayoutBuilder.RuntimeRoom nextCore = layoutBuilder.AllRooms[coreRoomIndex];
        Debug.Log($"Teleported to next core room {coreRoomIndex}: {nextCore.name}");
        TeleportToRoom(nextCore);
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

    public Vector2Int WorldToGridPos(Vector3 worldPos)
    {
        Vector3 local = worldPos - transform.position;
        int x = Mathf.FloorToInt(local.x / tileSize);
        int y = Mathf.FloorToInt(local.z / tileSize);
        return new Vector2Int(x, y);
    }

    public string GetPlayerLocation(out FloorLayoutBuilder.RuntimeRoom room)
    {
        room = null;
        if(player == null || layoutBuilder == null) return "";

        Vector2Int gridPos = WorldToGridPos(player.transform.position);
        return layoutBuilder.GetLocationDisplayName(gridPos.x, gridPos.y, out room);
    }

    public void AdvanceToNextFloor()
    {
        if(isStairCase) return;
        isStairCase = true;

        currentFloorIndex++;
        Debug.Log($"Advancing to Floor {currentFloorIndex}");
        GenerateFromMissionGraph(new Vector2Int(gridSize.x / 2, 2));

        isStairCase = false;
    }

    // Not Used currently - in previous project
    public void GenerateFromWFC(int floorIndex, Vector2Int entrancePos) 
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

                        FloorLayoutBuilder.RuntimeRoom room = layoutBuilder.GetRoomAt(x, y);
                        if (room != null)
                        {
                            foreach (MeshRenderer rend in roomInstance.GetComponentsInChildren<MeshRenderer>())
                            {
                                rend.material.color = room.debugColor;
                            }
                        }
                    }
                }
            }
        }
    }

    void PlaceStairsPostWFC(Vector2Int pos, GameObject stairPrefab)
    {
        if (stairPrefab == null || !IsValidGridPos(pos)) return;

        // Find existing room object at this coordinate
        Transform existingRoom = transform.Find($"Room Location: {pos.x}_{pos.y}");
        if (existingRoom != null)
        {
            Vector3 posToUse = existingRoom.position;
            Quaternion rotToUse = existingRoom.rotation;

            DestroyImmediate(existingRoom.gameObject);

            GameObject stairObj = Instantiate(stairPrefab, posToUse, rotToUse, transform);
            stairObj.name = $"Stair Position: {pos.x}_{pos.y}";
        }
    }
}