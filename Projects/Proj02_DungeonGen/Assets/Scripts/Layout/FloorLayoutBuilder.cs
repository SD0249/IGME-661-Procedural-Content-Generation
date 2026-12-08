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
                    PlaceCorridor(room.bounds.center, neighbor.bounds.center);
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
            new Vector2Int(2, 3)  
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

    private void PlaceCorridor(Vector2 startFloat, Vector3 endFloat)
    {
        Vector2Int current = new Vector2Int(Mathf.FloorToInt(startFloat.x), Mathf.FloorToInt(startFloat.y));
        Vector2Int target = new Vector2Int(Mathf.FloorToInt(endFloat.x), Mathf.FloorToInt(endFloat.y));

        // Walk horizontally then vertically
        while(current.x != target.x)
        {
            if(RoomGrid[current.x, current.y] == 0) // If current cell is empty, assign it corridor
                RoomGrid[current.x, current.y] = -1;
            
            current.x += (target.x > current.x) ? 1 : -1;   
        }

        while(current.y != target.y)
        {
            if(RoomGrid[current.x, current.y] == 0)
                RoomGrid[current.x, current.y] = -1;

            current.y += (target.y > current.y) ? 1 : -1;
        }
    }
}
