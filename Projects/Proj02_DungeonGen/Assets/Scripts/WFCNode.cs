using System.Collections.Generic;
using UnityEngine;

// Each tile in dungeon starts with all possible tiles (maximum entropy)
// WFC runs and determines what tile each cell would be
public class WFCNode
{
    public Vector2Int gridPosition;
    public List<RotatedTiles> possibleTiles;     // Holds all possible tile set 

    public RotatedTiles collapsedTile = null;

    public bool IsCollapsed => (collapsedTile != null);
    public int Entropy => possibleTiles.Count;

    public WFCNode (Vector2Int pos, List<RotatedTiles> allTiles)
    {
        gridPosition = pos;
        possibleTiles = new List<RotatedTiles>(allTiles);
    }
}
