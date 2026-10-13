using UnityEngine;

// Instead of creating various Dungeon tile SOs, 
// we can get tile type for rotated Dungeon Tiles with this method
public class RotatedTiles
{
    public DungeonTile baseTile;
    public int rotation;            // 0 = 0 degrees, 1 = 90 degrees. 2 = 180 degress, 3 = 270 degrees

    public RotatedTiles(DungeonTile tile, int _rotation)
    {
        baseTile = tile;
        rotation = _rotation;
    }

    public TileType GetTileType(int sideIndex)
    {
        // Order before rotation: 0--> North, 1--> West, 2--> South, 3-->East
        int beforeRotation = (sideIndex + rotation) % 4;
        return baseTile.GetTileType(beforeRotation);
    }
}
