using UnityEngine;

[CreateAssetMenu(fileName = "DungeonTile", menuName = "Scriptable Objects/DungeonTile")]
public class DungeonTile : ScriptableObject
{
    public GameObject prefab;   // Prefab of this tile

    // Allowed tile types are different by direction
    public TileType north;    
    public TileType west;
    public TileType south;
    public TileType east;

    public int localHeightLevel = 0; // 0 = Ground, 1 = Raised(something like stair case)

    // In a tile type, there could be various tiles that are allowed.
    // Weight is used to controll how much a certain tile will appear when that tile type is chosen
    [Range(1, 100)]
    public int weight = 10;

    public float spawnYOffset = 0f;

    public TileType GetTileType(int index)
    {
        switch(index)
        {
            case 0:
                return north;
            case 1:
                return west;
            case 2:
                return south;
            case 3:
                return east;
            default:
                return TileType.EMPTY;
        }
    }
}

// Types of tiles that can be placed
public enum TileType
{
    EMPTY,   // Out of bounds space 
    WALL,   // Solid flat wall face
    OPEN,   // Walkable space
    OPEN_L1 // Open walkable space at elevated height
}