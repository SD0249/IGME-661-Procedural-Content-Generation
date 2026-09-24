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

    public AnimationCurve heightCurve;
    private Texture2D textureAtlas;

    private Dictionary<string, TextureUV> textureSets;

    public TextureType[] regions;

    void OnAwake() {
        
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // ----------------------------------------------------------
        // TextureAtlas Generation
        // ----------------------------------------------------------
        UnityEngine.Debug.Log("Starting");

        textureAtlas = TextureAtlas.instance.CreateAtlasComponentData(DirectoryName, OutputFileName, ImageSize);

        UnityEngine.Debug.Log("Done with creation of texture atlas.");


        // ----------------------------------------------------------
        // Terrain Generation
        // ----------------------------------------------------------
        // since we're drawing quads we need an extra dimension of variables to account for
		// the end of the quad square. You can't make a quad if x or y are 1 otherwise and
		// you will always draw one less than the size put in for width and depth
		Width = Width + 1;
		Depth = Depth + 1;

         // Load texture set dictionary
        // ** This could possibly cause conflict with how CreateTextureAtlas is set up, so that might have to move to awake
        textureSets = TextureAtlas.instance.CreateTextureTiles(TextureAtlas.instance.LoadUVCoordinates());

        // create a height map using perlin noise and fractal brownian motion
        mTerrainNoise = new NoiseAlgorithm();
        mTerrainNoise.InitializeNoise(Width, Depth, RandomSeed);
        mTerrainNoise.InitializePerlinNoise(Frequency, Amplitude, Octaves, 
            Lacunarity, Gain, Scale, NormalizeBias);
        NativeArray<float> terrainHeightMap = new NativeArray<float>((Width) * (Depth), Allocator.Persistent);
        mTerrainNoise.setNoise(terrainHeightMap, 0, 0);
        
        // create the mesh and set it to the terrain variable
        mRealTerrain = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mRealTerrain.transform.position = new Vector3(0, 0, 0);
        // Assign TextureAtlas Material to MeshRenderer
        MeshRenderer meshRenderer = mRealTerrain.GetComponent<MeshRenderer>();
        MeshFilter meshFilter = mRealTerrain.GetComponent<MeshFilter>();
        meshRenderer.material = TerrainMaterial;
        meshRenderer.material.mainTexture = textureAtlas;
        meshFilter.mesh = GenerateTerrainMesh(terrainHeightMap);
        terrainHeightMap.Dispose();
        NoiseAlgorithm.OnExit();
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
    public Mesh GenerateTerrainMesh(NativeArray<float> heightMap)
    {
        int width = Width, depth = Depth;
        int height = MaxHeight;
        int indicesIndex = 0;
        int vertexIndex = 0;
        int vertexMultiplier = 4; // create quads to fit uv's to so we can use more than one uv (4 vertices to a quad)

        Mesh terrainMesh = new Mesh();
        List<Vector3> vert = new List<Vector3>(width * depth * vertexMultiplier);
        List<int> indices = new List<int>(width * depth * 6);
        List<Vector2> uvs = new List<Vector2>(width * depth);

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                if (x < (width - 1) && z < (depth - 1))
                {
                    // note: since perlin goes up to 1.0 multiplying by a height will tend to set
                    // the average around maxheight/2. We remove most of that extra by subtracting maxheight/2
                    // so our ground isn't always way up in the air
                    //float y = heightMap[(x) * (depth) + (z)] * height - (MaxHeight / 2.0f);
                    //float useAltXPlusY = heightMap[(x + 1) * (depth) + (z)] * height - (MaxHeight / 2.0f);
                    //float useAltZPlusY = heightMap[(x) * (depth) + (z + 1)] * height - (MaxHeight / 2.0f);
                    //float useAltXAndZPlusY = heightMap[(x + 1) * (depth) + (z + 1)] * height - (MaxHeight / 2.0f);

                    float y = heightCurve.Evaluate(heightMap[(x) * (depth) + (z)]);
                    float useAltXPlusY = heightCurve.Evaluate(heightMap[(x + 1) * (depth) + (z)]);
                    float useAltZPlusY = heightCurve.Evaluate(heightMap[(x) * (depth) + (z + 1)]);
                    float useAltXAndZPlusY = heightMap[(x + 1) * (depth) + (z + 1)];

                    y = y * height - (MaxHeight / 2.0f);
                    useAltXPlusY = useAltXPlusY * height - (MaxHeight / 2.0f);
                    useAltZPlusY = useAltZPlusY * height - (MaxHeight / 2.0f);
                    useAltXAndZPlusY = useAltXAndZPlusY * height - (MaxHeight / 2.0f);

                    vert.Add(new float3(x, y, z));
                    vert.Add(new float3(x, useAltZPlusY, z + 1)); 
                    vert.Add(new float3(x + 1, useAltXPlusY, z));  
                    vert.Add(new float3(x + 1, useAltXAndZPlusY, z + 1));

                    // add uv depending on height assign uv coordinate 
                    // remember to give it all 4 sides of the image coords
                    for(int i = 0; i < regions.Length; i++) {
                        if(heightMap[x * depth + z] < regions[i].height) {
                            // Retrieve that texture
                            if(textureSets.ContainsKey(regions[i].name))
                            {
                                TextureUV texture = textureSets[regions[i].name];
                                uvs.Add(new Vector2(texture.pixelStartX, texture.pixelStartY));
                                uvs.Add(new Vector2(texture.pixelEndX, texture.pixelStartY));
                                uvs.Add(new Vector2(texture.pixelStartX, texture.pixelEndY));
                                uvs.Add(new Vector2(texture.pixelEndX, texture.pixelEndY));
                            }
                            else
                            {
                                Debug.Log(regions[i].name + " is not present in dictionary.");
                            }
                            break;
                        }
                    }
                    
                    // uvs.Add(new Vector2(0.0f,0.0f));
                    // uvs.Add(new Vector2(0.0f,1.0f));
                    // uvs.Add(new Vector2(1.0f,0.0f));
                    // uvs.Add(new Vector2(1.0f,1.0f));
                    
                    // front or top face indices for a quad
                    //0,2,1,0,3,2
                    indices.Add(vertexIndex);
                    indices.Add(vertexIndex + 1);
                    indices.Add(vertexIndex + 2);
                    indices.Add(vertexIndex + 3);
                    indices.Add(vertexIndex + 2);
                    indices.Add(vertexIndex + 1);
                    indicesIndex += 6;
                    vertexIndex += vertexMultiplier;
                }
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
}

[System.Serializable]
public struct TextureType
{
    public string name;
    public float height;    // Assigned values
}
