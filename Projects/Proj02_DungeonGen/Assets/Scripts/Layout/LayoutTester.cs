using UnityEngine;

public class LayoutTester : MonoBehaviour
{
    public MissionGraph graph;
    public Vector2Int gridSize = new Vector2Int(20, 20);
    public float cellVisualSize = 5f;
    public int minFillerRooms = 1;
    public int maxFillerRooms = 2;
    public int bonusSideRooms = 2;

    private FloorLayoutBuilder builder;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GeneratePreview();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    [ContextMenu("Generate Preview")]
    public void GeneratePreview()
    {
        builder = new FloorLayoutBuilder(gridSize, minFillerRooms, maxFillerRooms, bonusSideRooms);

        // Retry up to 25 times 
        for(int attempt = 0; attempt < 25; attempt++)
        {
            Vector2Int startPos = new Vector2Int(gridSize.x / 2, 2);
            if(builder.BuildLayout(graph, startPos))
            {
                Debug.Log($"Layout build success on attempt {attempt + 1} with a total of {builder.AllRooms.Count} rooms.");
                return;
            }
        }

        Debug.LogWarning("Failed to fit all rooms - Try increasing gridSize");
    }

    void OnDrawGizmos()
    {
        if(builder == null || builder.RoomGrid == null) return;

        for(int x = 0; x < gridSize.x; x++)
        {
            for(int y = 0; y < gridSize.y; y++)
            {
                int cellVal = builder.RoomGrid[x, y];
                Vector3 pos = transform.position + new Vector3(x * cellVisualSize, 0, y * cellVisualSize);

                if(cellVal == 0)       // If Empty
                {
                    Gizmos.color = new Color(0.2f, 0.2f, 0.2f, 0.15f);
                    Gizmos.DrawCube(pos, new Vector3(cellVisualSize * 0.95f, 0.1f, cellVisualSize * 0.95f));
                }
                else if(cellVal == -1) // If corridor
                {
                    Gizmos.color = Color.gray;
                    Gizmos.DrawCube(pos, new Vector3(cellVisualSize * 0.6f, 0.5f, cellVisualSize * 0.6f));
                }
                else                    // Custom room
                {
                    FloorLayoutBuilder.RuntimeRoom room = builder.AllRooms.Find(room => room.id == cellVal);
                    Gizmos.color = room != null ? room.debugColor : Color.white;
                    Gizmos.DrawCube(pos, new Vector3(cellVisualSize * 0.95f, 1f, cellVisualSize * 0.95f));
                }
            }
        }
    }
}
