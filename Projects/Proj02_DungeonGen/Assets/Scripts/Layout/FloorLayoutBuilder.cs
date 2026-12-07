using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Floor Layout Builder takes MissionGraph using it as 'KEY' rooms(must-haves) 
/// and creates a dungeon layout where WFC will decide local generation in 3D
/// </summary>
public class FloorLayoutBuilder
{
    // Internal runtime node to be used when expanding given MissionGraph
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
        return true;
    }



    private void ExpandGraph(MissionGraph graph)
    {

    }

    private RuntimeRoom CreateRandomFillerRoom(int id, string name)
    {
        return new RuntimeRoom();
    }

    private void ConnectRooms(RuntimeRoom a, RuntimeRoom b) {

    }

    private bool TryPlaceRoomNear(RuntimeRoom target, RuntimeRoom anchor)
    {
        return false;
    }

    private bool TryPlaceRoomAt(RuntimeRoom room, Vector2Int origin)
    {
        return true;
    }

    private void PlaceCorridor(Vector2 startFloat, Vector3 endFloat)
    {

    }
}
