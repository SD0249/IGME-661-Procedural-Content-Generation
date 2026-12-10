using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

public class GrayboxTileGenerator : EditorWindow
{
    private float tileSize = 30f;
    private float roomWallHeight = 7f;
    private float corridorWallHeight = 3.5f;
    private float wallThickness = 1.5f;

    [MenuItem("Tools/Dungeon WFC/Generate Graybox Tiles")]
    public static void ShowWindow()
    {
        GetWindow<GrayboxTileGenerator>("Graybox WFC Tiles");
    }

    private void OnGUI()
    {
        GUILayout.Label("Graybox Tile Settings", EditorStyles.boldLabel);
        tileSize = EditorGUILayout.FloatField("Tile Size (matches Generator)", tileSize);
        roomWallHeight = EditorGUILayout.FloatField("Room Wall Height", roomWallHeight);
        corridorWallHeight = EditorGUILayout.FloatField("Corridor Wall Height", corridorWallHeight);
        wallThickness = EditorGUILayout.FloatField("Wall Thickness", wallThickness);

        if (GUILayout.Button("Generate Graybox Prefabs & SOs"))
        {
            GenerateAll();
        }
    }

    private void GenerateAll()
    {
        string folderPath = "Assets/GrayboxTiles";
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder("Assets", "GrayboxTiles");
        }

        // Socket order: North (0), West (1), South (2), East (3)
        var definitions = new (string name, TileType n, TileType w, TileType s, TileType e, Color floorColor)[]
        {
            // Void
            ("00_Void_Empty",           TileType.EMPTY,     TileType.EMPTY,     TileType.EMPTY,     TileType.EMPTY,     Color.clear),

            // Room Interior & Perimeter
            ("01_Room_Center",          TileType.FLOOR,     TileType.FLOOR,     TileType.FLOOR,     TileType.FLOOR,     new Color(0.35f, 0.45f, 0.6f)),
            ("02_Room_Wall",            TileType.WALL,      TileType.FLOOR,     TileType.FLOOR,     TileType.FLOOR,     new Color(0.35f, 0.45f, 0.6f)),
            ("03_Room_Corner",          TileType.WALL,      TileType.WALL,      TileType.FLOOR,     TileType.FLOOR,     new Color(0.35f, 0.45f, 0.6f)),
            ("04_Room_Alcove_3Wall",    TileType.WALL,      TileType.WALL,      TileType.WALL,      TileType.FLOOR,     new Color(0.35f, 0.45f, 0.6f)),

            // Room Doorways
            ("05_Room_Door_Straight",   TileType.CONNECTOR, TileType.FLOOR,     TileType.FLOOR,     TileType.FLOOR,     new Color(0.35f, 0.45f, 0.6f)),
            ("06_Room_Door_Corner_A",   TileType.CONNECTOR, TileType.WALL,      TileType.FLOOR,     TileType.FLOOR,     new Color(0.35f, 0.45f, 0.6f)),
            ("07_Room_Door_Corner_B",   TileType.WALL,      TileType.CONNECTOR, TileType.FLOOR,     TileType.FLOOR,     new Color(0.35f, 0.45f, 0.6f)),
            ("08_Room_Door_Corner_Both", TileType.CONNECTOR, TileType.FLOOR, TileType.FLOOR, TileType.CONNECTOR, new Color(0.35f, 0.45f, 0.6f)),

            // Room End-Cap & Tube Doorways
            ("09_Room_EndCap_1Door",    TileType.CONNECTOR, TileType.WALL,      TileType.WALL,      TileType.FLOOR,     new Color(0.35f, 0.45f, 0.6f)),
            ("10_Room_EndCap_1Door_Mirror", TileType.CONNECTOR, TileType.FLOOR, TileType.WALL,      TileType.WALL,      new Color(0.35f, 0.45f, 0.6f)),
            ("11_Room_Tube_1Door",      TileType.CONNECTOR, TileType.FLOOR,     TileType.WALL,      TileType.FLOOR,     new Color(0.35f, 0.45f, 0.6f)),
            ("12_Room_Tube_2Door",      TileType.CONNECTOR, TileType.FLOOR,     TileType.CONNECTOR, TileType.FLOOR,     new Color(0.35f, 0.45f, 0.6f)),
            ("13_Room_EndCap_TipDoor",    TileType.WALL,      TileType.CONNECTOR, TileType.WALL,      TileType.FLOOR,     new Color(0.35f, 0.45f, 0.6f)),
            ("14_Room_EndCap_TipDoor_Mirror", TileType.FLOOR,     TileType.WALL,  TileType.WALL,      TileType.CONNECTOR, new Color(0.35f, 0.45f, 0.6f)),
            ("15_Room_EndCap_2Door_A",    TileType.CONNECTOR, TileType.FLOOR,     TileType.WALL,      TileType.CONNECTOR, new Color(0.35f, 0.45f, 0.6f)),
            ("16_Room_EndCap_2Door_Mirror", TileType.CONNECTOR, TileType.CONNECTOR, TileType.WALL, TileType.FLOOR, new Color(0.35f, 0.45f, 0.6f)),
            ("17_Room_EndCap_2Door_B",    TileType.CONNECTOR, TileType.CONNECTOR, TileType.FLOOR,     TileType.WALL,      new Color(0.35f, 0.45f, 0.6f)),
            ("18_Room_Isolated_4Wall",    TileType.WALL,      TileType.WALL,      TileType.WALL,      TileType.WALL,      new Color(0.35f, 0.45f, 0.6f)),
            ("19_Room_Tube_2Door_Mirror",   TileType.CONNECTOR, TileType.FLOOR, TileType.CONNECTOR, TileType.WALL,      new Color(0.35f, 0.45f, 0.6f)),

            // Corridors 
            ("20_Corridor_DeadEnd",     TileType.CONNECTOR, TileType.WALL,      TileType.WALL,      TileType.WALL,      new Color(0.55f, 0.55f, 0.55f)),
            ("21_Corridor_Straight",    TileType.CONNECTOR, TileType.WALL,      TileType.CONNECTOR, TileType.WALL,      new Color(0.55f, 0.55f, 0.55f)),
            ("22_Corridor_Corner",      TileType.CONNECTOR, TileType.CONNECTOR, TileType.WALL,      TileType.WALL,      new Color(0.55f, 0.55f, 0.55f)),
            ("23_Corridor_TJunction",   TileType.CONNECTOR, TileType.CONNECTOR, TileType.CONNECTOR, TileType.WALL,      new Color(0.55f, 0.55f, 0.55f)),
            ("24_Corridor_Cross",       TileType.CONNECTOR, TileType.CONNECTOR, TileType.CONNECTOR, TileType.CONNECTOR, new Color(0.55f, 0.55f, 0.55f)),
        };

        List<DungeonTile> createdTiles = new List<DungeonTile>();

        foreach (var def in definitions)
        {
            GameObject root = new GameObject(def.name);
            bool isCorridor = def.name.StartsWith("20_") || def.name.StartsWith("21_") ||
                              def.name.StartsWith("22_") || def.name.StartsWith("23_") ||
                              def.name.StartsWith("24_");

            if (def.n != TileType.EMPTY)
            {
                // Base Floor
                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Floor";
                floor.transform.SetParent(root.transform);
                floor.transform.localPosition = new Vector3(0f, -0.25f, 0f);
                floor.transform.localScale = new Vector3(tileSize, 0.5f, tileSize);

                // Ceiling cap on corridors 
                // if (isCorridor)
                // {
                //     GameObject ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
                //     ceiling.name = "CorridorCeiling";
                //     ceiling.transform.SetParent(root.transform);
                //     ceiling.transform.localPosition = new Vector3(0f, corridorWallHeight + 0.25f, 0f);
                //     ceiling.transform.localScale = new Vector3(tileSize, 0.5f, tileSize);
                // }

                // Build each of the 4 edges (0=N, 1=W, 2=S, 3=E)
                TileType[] sides = { def.n, def.w, def.s, def.e };
                for (int i = 0; i < 4; i++)
                {
                    BuildEdgeGeometry(root.transform, i, sides[i], isCorridor);
                }
            }

            string prefabPath = $"{folderPath}/{def.name}.prefab";
            AssetDatabase.DeleteAsset(prefabPath);                      // Make sure to delete stale objects
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            DestroyImmediate(root);

            // Create DungeonTile ScriptableObject
            DungeonTile tileSO = ScriptableObject.CreateInstance<DungeonTile>();
            tileSO.prefab = savedPrefab;
            tileSO.north = def.n;
            tileSO.west = def.w;
            tileSO.south = def.s;
            tileSO.east = def.e;
            tileSO.weight = 10;

            string soPath = $"{folderPath}/{def.name}_SO.asset";
            AssetDatabase.CreateAsset(tileSO, soPath);
            createdTiles.Add(tileSO);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Generated {createdTiles.Count} graybox prefabs and DungeonTile SOs in {folderPath}");
    }

    private void BuildEdgeGeometry(Transform parent, int sideIndex, TileType type, bool isCorridor)
    {
        if (type == TileType.FLOOR || type == TileType.EMPTY) return;

        float activeWallHeight = isCorridor ? corridorWallHeight : roomWallHeight;
        float activeThickness = wallThickness;

        GameObject edgeHolder = new GameObject($"Edge_{sideIndex}_{type}");
        edgeHolder.transform.SetParent(parent);
        edgeHolder.transform.localPosition = Vector3.zero;
        float[] angles = { 0f, -90f, 180f, 90f };
        edgeHolder.transform.localRotation = Quaternion.Euler(0f, angles[sideIndex], 0f);

        float zPos = (tileSize * 0.5f) - (activeThickness * 0.5f);

        if (type == TileType.WALL)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "SolidWall";
            wall.transform.SetParent(edgeHolder.transform, false);
            wall.transform.localPosition = new Vector3(0f, activeWallHeight * 0.5f, zPos);
            wall.transform.localScale = new Vector3(tileSize, activeWallHeight, activeThickness);
        }
        else if (type == TileType.CONNECTOR)
        {
            // Keep archway opening height consistent (corridorWallHeight - 0.5f) on BOTH rooms and corridors
            float doorOpeningHeight = corridorWallHeight - 0.5f;
            float lintelHeight = activeWallHeight - doorOpeningHeight;
            float pillarWidth = tileSize * 0.3f;
            float offset = (tileSize * 0.5f) - (pillarWidth * 0.5f);

            GameObject leftJamb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftJamb.name = "DoorJamb_L";
            leftJamb.transform.SetParent(edgeHolder.transform, false);
            leftJamb.transform.localPosition = new Vector3(-offset, activeWallHeight * 0.5f, zPos);
            leftJamb.transform.localScale = new Vector3(pillarWidth, activeWallHeight, activeThickness);

            GameObject rightJamb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightJamb.name = "DoorJamb_R";
            rightJamb.transform.SetParent(edgeHolder.transform, false);
            rightJamb.transform.localPosition = new Vector3(offset, activeWallHeight * 0.5f, zPos);
            rightJamb.transform.localScale = new Vector3(pillarWidth, activeWallHeight, activeThickness);

            GameObject lintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lintel.name = "DoorLintel";
            lintel.transform.SetParent(edgeHolder.transform, false);
            lintel.transform.localPosition = new Vector3(0f, doorOpeningHeight + (lintelHeight * 0.5f), zPos);
            lintel.transform.localScale = new Vector3(tileSize - (pillarWidth * 2f), lintelHeight, activeThickness);
        }
    }
}