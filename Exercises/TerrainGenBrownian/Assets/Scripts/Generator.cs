using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using Unity.Mathematics;
using UnityEngine.Rendering;

/// <summary>
/// Generator - Creates TextureAtlas of textures and uses that to generate terrain
/// </summary>
public class Generator : MonoBehaviour
{
    // ** Fields for TextureAtlas generation
    public string DirectoryName = "blocks/Neverland";
    public string OutputFileName = "../atlas.png";
    public int ImageSize = 2048;

    // ** Fields for Terrain Generation

    public int chunkSize = 32;
    public int numChunksX = 4; 
    public int numChunksZ = 4;

    public int RandomSeed;
    public int Width; 
    public int Depth;
    public int MaxHeight;
    public Material TerrainMaterial;

    public float Frequency = 1.0f;
    public float Amplitude = 0.5f;
    public float Lacunarity = 2.0f;
    public float Gain = 0.5f;
    public int Octaves = 8;
    public float Scale = 0.01f;
    public float NormalizeBias = 1.0f;

    private GameObject mRealTerrain;
    private NoiseAlgorithm mTerrainNoise;
    private GameObject mLight;
    private float seedOffsetX;
    private float seedOffsetZ;

    public AnimationCurve heightCurve;
    private Texture2D textureAtlas;

    private Dictionary<string, TextureUV> textureSets;

    public TextureType[] regions;

    public IslandPropSpawner islandPropSpawner;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Derive deterministic offsets from RandomSeed
        float seedOffsetX = (RandomSeed * 15731) % 50000;
        float seedOffsetZ = (RandomSeed * 789221) % 50000;
        // UnityEngine.Random.InitState(RandomSeed);
        // seedOffsetX = UnityEngine.Random.Range(0f, 99999f);
        // seedOffsetZ = UnityEngine.Random.Range(0f, 99999f);

        // ----------------------------------------------------------
        // TextureAtlas Generation
        // ----------------------------------------------------------
        UnityEngine.Debug.Log("Starting");

        textureAtlas = TextureAtlas.instance.CreateAtlasComponentData(DirectoryName, OutputFileName, ImageSize);

        UnityEngine.Debug.Log("Done with creation of texture atlas.");


        // ----------------------------------------------------------
        // Terrain Generation
        // ----------------------------------------------------------
		Width = Width + 1;
		Depth = Depth + 1;

         // Load texture set dictionary
        // ** This could possibly cause conflict with how CreateTextureAtlas is set up, so that might have to move to awake
        textureSets = TextureAtlas.instance.CreateTextureTiles(TextureAtlas.instance.LoadUVCoordinates());

        // Generate All chunks
        for(int x = 0; x < numChunksX; x++)
        {
            for(int z = 0; z < numChunksZ; z++)
            {
                // Create GameObject for each chunk
                GameObject chunk = new GameObject($"Chunk[{x},{z}]");

                // Position chunk in world space
                chunk.transform.position = new Vector3(x * chunkSize, 0, z * chunkSize);
                chunk.transform.parent = this.transform;

                MeshRenderer meshRenderer = chunk.AddComponent<MeshRenderer>();
                MeshFilter meshFilter = chunk.AddComponent<MeshFilter>();
                MeshCollider meshCollider = chunk.AddComponent<MeshCollider>();
                meshRenderer.material = TerrainMaterial;
                meshRenderer.material.mainTexture = textureAtlas;

                // Pass chunk coordinate and generate terrain chunk mesh
                Mesh generatedMesh = GenerateTerrainMesh(x, z, chunkSize);

                meshFilter.mesh = generatedMesh;
                meshCollider.sharedMesh = generatedMesh;
            }
        }

        // ----------------------------------------------------------
        // Generate props
        // ----------------------------------------------------------
        islandPropSpawner.ClearAndSpawnProps(numChunksX * chunkSize, numChunksZ * chunkSize);
    }

    // Update is called once per frame
    void Update()
    {
        // you can change where the code happens to recreate things from start to update
		// remember to get rid of the terrain height map and recreate if the size changes or you will have
		// a memory leak
    }

    // create a new mesh with
    // perlin noise
    // makes a quad and connects it with the next quad
    // uses whatever texture the material is given
    public Mesh GenerateTerrainMesh(int chunkX, int chunkZ, int chunkSize)
    {
        int width = Width, depth = Depth;
        int height = MaxHeight;
        int indicesIndex = 0;
        int vertexIndex = 0;
        int vertexMultiplier = 4; // create quads to fit uv's to so we can use more than one uv (4 vertices to a quad)

        // Total world dimensions across all chunks for normalized falloff
        int totalWorldWidth = numChunksX * chunkSize;
        int totalWorldDepth = numChunksZ * chunkSize;

        Mesh terrainMesh = new Mesh();
        terrainMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        List<Vector3> vert = new List<Vector3>(width * depth * vertexMultiplier);
        List<int> indices = new List<int>(width * depth * 6);
        List<Vector2> uvs = new List<Vector2>(width * depth);

        for (int x = 0; x < chunkSize; x++)
        {
            for (int z = 0; z < chunkSize; z++)
            {
                // Compute global world coordinates for heightMap lookup 
                    int worldX = (chunkX * chunkSize) + x;
                    int worldZ = (chunkZ * chunkSize) + z;

                    // Fetch height values using Global coordinates
                    float rawY00 = GetHeight(worldX, worldZ, totalWorldWidth, totalWorldDepth);
                    float rawY01 = GetHeight(worldX, worldZ + 1, totalWorldWidth, totalWorldDepth);
                    float rawY10 = GetHeight(worldX + 1, worldZ, totalWorldWidth, totalWorldDepth);
                    float rawY11 = GetHeight(worldX + 1, worldZ + 1, totalWorldWidth, totalWorldDepth);

                    // Evaluate the height map value using height curve to control the height of it
                    float y00 = heightCurve.Evaluate(rawY00) * height;
                    float y01 = heightCurve.Evaluate(rawY01) * height;
                    float y10 = heightCurve.Evaluate(rawY10) * height;
                    float y11 = heightCurve.Evaluate(rawY11) * height;
                    
                    vert.Add(new float3(x, y00, z));    
                    vert.Add(new float3(x, y01, z + 1)); 
                    vert.Add(new float3(x + 1, y10, z));  
                    vert.Add(new float3(x + 1, y11, z + 1));

                    // Assign Region UVs based on noise depth
                    float quadNoise = rawY00;
                    bool regionFound = false;
                    for(int i = 0; i < regions.Length; i++) {
                        if(quadNoise < regions[i].height) {
                            // Retrieve that texture
                            if(textureSets.ContainsKey(regions[i].name))
                            {
                                TextureUV texture = textureSets[regions[i].name];
                                uvs.Add(new Vector2(texture.pixelStartX, texture.pixelStartY));
                                uvs.Add(new Vector2(texture.pixelEndX, texture.pixelStartY));
                                uvs.Add(new Vector2(texture.pixelStartX, texture.pixelEndY));
                                uvs.Add(new Vector2(texture.pixelEndX, texture.pixelEndY));
                                regionFound = true;
                            }
                            else
                            {
                                Debug.Log(regions[i].name + " is not present in dictionary.");
                            }
                            break;
                        }
                    }

                    if(!regionFound)
                    {
                        uvs.Add(new Vector2(0, 0));
                        uvs.Add(new Vector2(0, 1));
                        uvs.Add(new Vector2(1, 0));
                        uvs.Add(new Vector2(1, 1));
                    }
                    
                    // Triangle 1
                    indices.Add(vertexIndex);
                    indices.Add(vertexIndex + 1);
                    indices.Add(vertexIndex + 2);

                    // Triangle 2
                    indices.Add(vertexIndex + 2);
                    indices.Add(vertexIndex + 1);
                    indices.Add(vertexIndex + 3);
                    indicesIndex += 6;
                    vertexIndex += vertexMultiplier;
            }

        }
        
        // set the terrain var's for the mesh
        terrainMesh.vertices = vert.ToArray();
        terrainMesh.triangles = indices.ToArray();
        terrainMesh.SetUVs(0, uvs);
        
        // reset the mesh
        terrainMesh.RecalculateNormals();
        terrainMesh.RecalculateBounds();
       
        return terrainMesh;
    }

    // To give the 'NeverLand' feel, some values are manually adjusted
    public float GetHeight(int worldX, int worldZ, int totalWorldWidth, int totalWorldDepth)
    {
        // Use world coordinates with scale so noise transitions smoothly across chunks
        float sampleX = (worldX * Scale) + seedOffsetX;
        float sampleZ = (worldZ * Scale) + seedOffsetZ;

        float perlinValue = Mathf.PerlinNoise(sampleX, sampleZ);

        float dx = ((float)worldX / totalWorldWidth) * 2.0f - 1.0f;
        float dz = ((float)worldZ / totalWorldDepth) * 2.0f - 1.0f;
        float distFromCenter = Mathf.Sqrt(dx * dx + dz * dz);

        float centerHill = Mathf.Clamp01(1.0f - (distFromCenter * 1.3f));

        float combinedNoise = (perlinValue * 0.5f) + (centerHill * 0.5f);

        float islandRadius = 0.45f;
        float falloff = 1.0f;
        if (distFromCenter > islandRadius)
        {
            float t = (distFromCenter - islandRadius) / (0.75f - islandRadius);
            falloff = Mathf.Clamp01(1.0f - Mathf.SmoothStep(0f, 1f, t));
        }

        return Mathf.Clamp01(combinedNoise * falloff);
    }
}

[System.Serializable]
public struct TextureType
{
    public string name;
    public float height;    // Assigned values
}
