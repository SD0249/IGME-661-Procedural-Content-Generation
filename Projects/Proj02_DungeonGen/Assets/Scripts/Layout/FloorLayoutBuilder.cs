using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Floor Layout Builder takes MissionGraph using it as 'KEY' rooms(must-haves) 
/// and creates a dungeon layout where WFC will decide local generation in 3D
/// </summary>
public class FloorLayoutBuilder
{
    // Internal runtime node to be used when expanding given MissionGraph
    // Roomid types -->          0 = empty
    //                          -1 = corridor
    //                 1 or higher = unique Room ID
    public class RuntimeRoom
    {
        public int id;
        public string name;
        public Vector2Int size;
        public RectInt bounds;
        public Color debugColor;
        public bool isPlaced;
        public List<RuntimeRoom> neighbors = new List<RuntimeRoom>();
    }

    public int[,] RoomGrid { get; private set; }
    public List<RuntimeRoom> AllRooms { get; private set; } = new List<RuntimeRoom>();

    public HashSet<string> DoorwayEdges { get; private set; } = new HashSet<string>();   // Helps to know where corridor is
    public HashSet<string> CorridorEdges { get; private set; } = new HashSet<string>();  // Helps to know whether there are two corridors passing right next to each other and wall placement should happen

    private Vector2Int gridSize;
    private int minFillerBetween = 1;
    private int maxFillerBetween = 2;
    private int bonusSideRooms = 2;

    // Constructor - Designer can decide what to input here
    public FloorLayoutBuilder(Vector2Int gridSize, int minFiller = 1, int maxFiller = 2, int bonusRooms = 2)
    {
        this.gridSize = gridSize;
        this.minFillerBetween = minFiller;
        this.maxFillerBetween = maxFiller;
        this.bonusSideRooms = bonusRooms;
    }

    public bool BuildLayout(MissionGraph graph, Vector2Int entranceGridPos)
    {
        // Initialize Room Grid and get rid of all previous rooms that have been stored
        RoomGrid = new int[gridSize.x, gridSize.y];
        AllRooms.Clear();
        DoorwayEdges.Clear();
        CorridorEdges.Clear();

        // If inputs are not given well, do not build
        if(graph == null || graph.nodes.Count == 0) return false;

        // Inject other rooms in between key rooms in Mission Graph
        ExpandGraph(graph);

        // Place Entrance at given coordinate
        RuntimeRoom entrance = AllRooms[0];
        if(!TryPlaceRoomAt(entrance, entranceGridPos))  // Placement is handled inside function
        {
            // Clamp entrance inside grid bound if it is too close to edge
            Vector2Int clamped = new Vector2Int(
                Mathf.Clamp(entranceGridPos.x, 1, gridSize.x - entrance.size.x -1),
                Mathf.Clamp(entranceGridPos.y, 1, gridSize.y - entrance.size.y - 1)
            );
            if(!TryPlaceRoomAt(entrance, clamped)) return false;    // Even after clamping if it cannot be placed, this option is not going to work
                                                                    // Either grid size or entrance position needs to be adjusted
        }

        // Place all remaining rooms outward using BFS
        Queue<RuntimeRoom> placementQueue = new Queue<RuntimeRoom>();
        placementQueue.Enqueue(entrance);

        while(placementQueue.Count > 0)
        {
            RuntimeRoom current = placementQueue.Dequeue();

            foreach(RuntimeRoom neighbor in current.neighbors)
            {
                if(neighbor.isPlaced) continue;

                if(TryPlaceRoomNear(neighbor, current))
                {
                    placementQueue.Enqueue(neighbor);
                }
                else
                {
                    // Failed to fit a room - population needs to happen differently in expansion with seed change
                    return false;
                }
            }
        }

        // Carve corridors between every connected room pair
        HashSet<string> carvedPairs = new HashSet<string>();
        foreach (RuntimeRoom room in AllRooms)
        {
            foreach (RuntimeRoom neighbor in room.neighbors)
            {
                string pairKey = room.id < neighbor.id ? $"{room.id}_{neighbor.id}" : $"{neighbor.id}_{room.id}";
                if(!carvedPairs.Contains(pairKey))
                {
                    PlaceCorridor(room, neighbor);  // Connect all room with its neighbors
                    carvedPairs.Add(pairKey);
                }
            }
        }

        return true;
    }


    private void ExpandGraph(MissionGraph graph)
    {
        int nextId = 1;
        List<RuntimeRoom> coreRooms = new List<RuntimeRoom>();

        // Create core mission rooms
        foreach(MissionNodeData data in graph.nodes)
        {
            RuntimeRoom temp = new RuntimeRoom
            {
                id = nextId++,
                name = data.roomName,
                size = data.roomSize,
                debugColor = data.gizmoColor
            };
            coreRooms.Add(temp);
            AllRooms.Add(temp);
        }

        // Subdivide edges between core rooms with random rectangular filler rooms
        for(int i = 0; i < graph.nodes.Count; i++)
        {
            RuntimeRoom start = coreRooms[i];

            foreach(int targetIndex in graph.nodes[i].connectedNodeIndices)
            {
                // Check whether index is valid and choose destination room
                if(targetIndex < 0 || targetIndex >= coreRooms.Count) continue;
                RuntimeRoom destination = coreRooms[targetIndex];

                int fillerCount = Random.Range(minFillerBetween, maxFillerBetween + 1);
                RuntimeRoom previous = start;

                for(int f = 0; f < fillerCount; f++)
                {
                    RuntimeRoom filler = CreateRandomFillerRoom(nextId++, "Filler");
                    filler.name = "Filler";
                    filler.debugColor = Color.cyan;
                    AllRooms.Add(filler);
                    ConnectRooms(previous, filler);
                    previous = filler;
                }

                ConnectRooms(previous, destination);
            }
        }

        // Add optional dead end bonus rooms off random existing rooms
        for(int i = 0; i < bonusSideRooms; i++)
        {
            RuntimeRoom anchor = AllRooms[Random.Range(0, AllRooms.Count)];
            RuntimeRoom bonus = CreateRandomFillerRoom(nextId++, "BonusRoom");
            bonus.name = "Bonus";
            bonus.debugColor = new Color(1f, 0.8f, 0.2f);  
            AllRooms.Add(bonus);
            ConnectRooms(anchor, bonus);
        }
    }

    private RuntimeRoom CreateRandomFillerRoom(int id, string type)
    {
        // Possibility of room sizes
        Vector2Int[] possibleSizes =
        {
            new Vector2Int(1, 1),
            new Vector2Int(1, 2),
            new Vector2Int(2, 1),
            new Vector2Int(2, 2),
            new Vector2Int(2, 3),
            new Vector2Int(3, 2),
            new Vector2Int(3, 3),
            new Vector2Int(3, 4),
            new Vector2Int(4, 3),
            new Vector2Int(4, 4)
        };

        return new RuntimeRoom
        {
            id = id,
            name = $"{type}_{id}",
            size = possibleSizes[Random.Range(0, possibleSizes.Length)],
            debugColor = new Color(Random.Range(0.3f, 0.7f), Random.Range(0.5f, 0.9f), 1f)  
        };
    }

    private void ConnectRooms(RuntimeRoom a, RuntimeRoom b) {
        if(!a.neighbors.Contains(b))
            a.neighbors.Add(b);

        if(!b.neighbors.Contains(a)) 
            b.neighbors.Add(a);
    }

    private bool TryPlaceRoomNear(RuntimeRoom target, RuntimeRoom anchor)
    {
        // Try 40 random positions within 3 - 6 tile range of anchor room
        for(int attempt = 0; attempt < 40; attempt++)
        {
            int offsetX = Random.Range(-6, 7);
            int offsetY = Random.Range(-6, 7);
            if(Mathf.Abs(offsetX) + Mathf.Abs(offsetY) < 3) continue;

            Vector2Int potentialPos = new Vector2Int(
                Mathf.RoundToInt(anchor.bounds.center.x) + offsetX,
                Mathf.RoundToInt(anchor.bounds.center.y) + offsetY
            );

            if(TryPlaceRoomAt(target, potentialPos))
            {
                return true;
            }
        }

        return false;
    }

    private bool TryPlaceRoomAt(RuntimeRoom room, Vector2Int origin)
    {
        RectInt potentialRect = new RectInt(origin.x, origin.y, room.size.x, room.size.y);

        // 1 cell border needs to exist for wall placement - If not true abort
        if(potentialRect.xMin < 1 || potentialRect.yMin < 1 || 
            potentialRect.xMax > gridSize.x - 1 || potentialRect.yMax > gridSize.y - 1)
        {
            return false;
        }

        // Check 1 cell buffer around room so rooms don't merge with each other
        for(int x = potentialRect.xMin -1; x <= potentialRect.xMax; x++)
        {
            for(int y = potentialRect.yMin -1; y <= potentialRect.yMax; y++)
            {
                if(RoomGrid[x, y] != 0) return false;
            }
        }

        // Stamp room ID on grid
        for(int x = potentialRect.xMin; x < potentialRect.xMax; x++)
        {
            for(int y = potentialRect.yMin; y < potentialRect.yMax; y++)
            {
                RoomGrid[x, y] = room.id;
            }
        }

        room.bounds = potentialRect;
        room.isPlaced = true;
        return true;
    }

    private void PlaceCorridor(RuntimeRoom roomA, RuntimeRoom roomB)
    {
        Vector2Int start = new Vector2Int(
            Mathf.FloorToInt(roomA.bounds.center.x),
            Mathf.FloorToInt(roomA.bounds.center.y)
        );
        Vector2Int end = new Vector2Int(
            Mathf.FloorToInt(roomB.bounds.center.x),
            Mathf.FloorToInt(roomB.bounds.center.y)
        );

        // A* search on RoomGrid
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        Dictionary<Vector2Int, int> costSoFar = new Dictionary<Vector2Int, int>();
        List<Vector2Int> openSet = new List<Vector2Int> { start };

        cameFrom[start] = start;
        costSoFar[start] = 0;

        Vector2Int[] direction = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while(openSet.Count > 0)
        {
            // Pop node with lowest cost and apply manhattan heuristic
            int bestIndex = 0;
            int bestScore = costSoFar[openSet[0]] + Manhattan(openSet[0], end);
            for(int i = 1; i < openSet.Count; i++)
            {
                int score = costSoFar[openSet[i]] + Manhattan(openSet[i], end);
                if(score < bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            Vector2Int current = openSet[bestIndex];
            openSet.RemoveAt(bestIndex);

            if(current == end) break;

            foreach(Vector2Int dir in direction)
            {
                Vector2Int next = current + dir;

                // Stay inside 1 cell outer border
                if(next.x < 1 || next.y < 1 || next.x >= gridSize.x - 1 || next.y >= gridSize.y - 1)
                    continue;

                int cellVal = RoomGrid[next.x, next.y];

                // Block walking through any room other than roomA or roomB
                if(cellVal > 0 && cellVal != roomA.id && cellVal != roomB.id) 
                    continue;

                int stepCost = GetStepCost(current, next, dir, cellVal, roomA.id, roomB.id);
                int newCost = costSoFar[current] + stepCost;

                if(!costSoFar.ContainsKey(next) || newCost < costSoFar[next])
                {
                    costSoFar[next] = newCost;
                    cameFrom[next] = current;
                    if(!openSet.Contains(next)) openSet.Add(next);
                }
            }
        }

        // Reconstruct path and update cell ids
        if(!cameFrom.ContainsKey(end)) return;

        Vector2Int trace = end;
        while(trace != start)
        {
            Vector2Int prev = cameFrom[trace];

            // If this cell is empty, register it as corridor
            if(RoomGrid[trace.x, trace.y] == 0)
            {
                RoomGrid[trace.x, trace.y] = -1;
            }
            if(RoomGrid[prev.x, prev.y] == 0)
            {
                RoomGrid[prev.x, prev.y] = -1;
            }

            int valA = RoomGrid[trace.x, trace.y];
            int valB = RoomGrid[prev.x, prev.y];

            // If one side is a room and other side is corridor or different room, this edge should be a doorway
            if((valA > 0 && valB == -1) || (valB > 0 && valA == -1) || (valA > 0 && valB > 0 && valA != valB))
            {
                RegisterDoorway(trace, prev);
            }
            else if(valA == -1 && valB == -1)   // Corridors right next to each other!
            {
                RegisterCorridorEdge(trace, prev);
            }

            trace = prev;
        }
    }

    private int GetStepCost(Vector2Int current, Vector2Int next, Vector2Int moveDir, int nextCellVal, int roomAId, int roomBId)
    {
        // Stepping inside start/goal room or reusing an existing corridor is cheap
        if(nextCellVal != 0) return 1;

        // Check perpendicular neighbors of next to prevent wider than 1 corridor
        Vector2Int perpendicularA = new Vector2Int(-moveDir.y, moveDir.x);
        Vector2Int perpendicularB = new Vector2Int(moveDir.y, -moveDir.x);

        bool touchesCorridorSideways = IsCorridor(next + perpendicularA) || IsCorridor(next + perpendicularB);

        // If so apply heavy penalty to prevent above issue (stepping inside another room)
        if(touchesCorridorSideways) return 30;

        // Also try and avoid making path along outerwalls of unrelated rooms
        Vector2Int[] direction = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        foreach(Vector2Int dir in direction)
        {
            Vector2Int adj = next + dir;
            if(adj.x >= 0 && adj.y >= 0 && adj.x < gridSize.x && adj.y < gridSize.y)
            {
                int adjVal = RoomGrid[adj.x, adj.y];
                if(adjVal > 0 && adjVal != roomAId && adjVal != roomBId)
                {
                    return 12;
                }
            }
        }

        return 4;   // Normal empty space cost
    }

    private bool IsCorridor(Vector2Int pos)
    {
        if(pos.x < 0 || pos.y < 0 || pos.x >= gridSize.x || pos.y >= gridSize.y) return false;  // No need to check
        return RoomGrid[pos.x, pos.y] == -1;   // Check whether it is corridor by id
    }

    private int Manhattan(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    public bool HasCorridorBetween(Vector2Int a, Vector2Int b)
    {
        return CorridorEdges.Contains(GetEdgeKey(a, b));
    }

    public bool HasDoorwayBetween(Vector2Int a, Vector2Int b)
    {
        return DoorwayEdges.Contains(GetEdgeKey(a,b));
    }

    private void RegisterCorridorEdge(Vector2Int a, Vector2Int b)
    {
        CorridorEdges.Add(GetEdgeKey(a, b));
    }

    private void RegisterDoorway(Vector2Int a, Vector2Int b)
    {
        DoorwayEdges.Add(GetEdgeKey(a, b));
    }

    private string GetEdgeKey(Vector2Int a, Vector2Int b)
    {
        return (a.x < b.x || (a.x == b.x && a.y < b.y)) 
            ? $"{a.x}, {a.y}|{b.x}, {b.y}"
            : $"{b.x}, {b.y}|{a.x}, {a.y}";
    }

    // ** Retrieving information from layout builder
    public RuntimeRoom GetRoomAt(int x, int y) 
    {
        int id = RoomGrid[x, y];
        if(id <= 0) return null;    // Exclude void and non rooms
        return AllRooms.Find(room => room.id == id);
    }

    public string GetLocationDisplayName(int x, int y, out RuntimeRoom room)
    {
        room = null;
        if(RoomGrid == null || x < 0 || y < 0 || x >= gridSize.x || y >= gridSize.y) 
            return "";

        int id = RoomGrid[x, y];
        if(id == -1) return "Corridor";
        if(id <= 0) return "";

        room = AllRooms.Find(r => r.id == id);
        return room != null ? room.name : "";
    }
}
