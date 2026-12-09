using System.Collections.Generic;
using UnityEngine;

public class DungeonManager : MonoBehaviour
{
    public GameObject floorPrefab; // Prefab with Generator script attached
    public Transform playerTransform;
    public float floorHeightOffset = 100f; // Matching 100x100x100 tile scale
    
    private Dictionary<int, Generator> floors = new Dictionary<int, Generator>();
    private int currentFloorIndex = 0;

    void Start()
    {
        // Build Floor 0 with entrance at cell (0, 0)
        BuildFloor(0, Vector2Int.zero);
    }

    public void OnPlayerReachedStairs()
    {
        Generator currentFloor = floors[currentFloorIndex];
        
        int nextFloorIndex = currentFloorIndex + 1;
        
        // Pass current floor's exit stairs position as next floor's entrance position!
        Vector2Int entrancePosForNextFloor = currentFloor.ExitStairGridPos;

        BuildFloor(nextFloorIndex, entrancePosForNextFloor);

        currentFloorIndex = nextFloorIndex;
        
        // Disable older floors to optimize memory/draw calls
        UpdateFloorStates();
    }

    void BuildFloor(int floorIndex, Vector2Int entrancePos)
    {
        if (floors.ContainsKey(floorIndex)) return;

        Vector3 spawnPos = new Vector3(0, floorIndex * floorHeightOffset, 0);
        GameObject newFloorObj = Instantiate(floorPrefab, spawnPos, Quaternion.identity, transform);
        newFloorObj.name = $"Floor_{floorIndex}";

        Generator floorGenerator = newFloorObj.GetComponent<Generator>();
        // floorGenerator.Generate(floorIndex, entrancePos);

        floors.Add(floorIndex, floorGenerator);

        // Move the scene player to entrance
        MovePlayerToPosition(floorGenerator.GetWorldPositionOfCell(entrancePos));
    }

    void UpdateFloorStates()
    {
        foreach (var kvp in floors)
        {
            int idx = kvp.Key;
            Generator gen = kvp.Value;
            
            // Keep only current and adjacent floor active
            gen.gameObject.SetActive(Mathf.Abs(idx - currentFloorIndex) <= 1);
        }
    }

    void MovePlayerToPosition(Vector3 targetPosition)
    {
        if (playerTransform == null) return;

        // Disable CharacterController briefly during teleport so physics doesn't block move
        CharacterController cc = playerTransform.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        // Move position
        playerTransform.position = targetPosition;

        if (cc != null) cc.enabled = true;
    }
}