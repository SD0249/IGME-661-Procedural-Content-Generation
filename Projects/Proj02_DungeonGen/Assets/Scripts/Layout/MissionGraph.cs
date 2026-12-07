using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class MissionNodeData
{
    public string roomName = "room";
    public Vector2Int roomSize = new Vector2Int(2, 2);
    public Color gizmoColor = Color.cyan;

    public List<int> connectedNodeIndices = new List<int>();
}

// ** MUST HAVES to a DUNGEON path
[CreateAssetMenu(fileName = "MissionGraph", menuName = "Scriptable Objects/MissionGraph")]
public class MissionGraph : ScriptableObject
{
    public List<MissionNodeData> nodes = new List<MissionNodeData>();
}
