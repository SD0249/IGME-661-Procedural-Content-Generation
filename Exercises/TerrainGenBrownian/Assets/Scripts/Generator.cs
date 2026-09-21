using UnityEngine;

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

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // ----------------------------------------------------------
        // TextureAtlas Generation
        // ----------------------------------------------------------
        UnityEngine.Debug.Log("Starting");

        TextureAtlas.instance.CreateAtlasComponentData(DirectoryName, OutputFileName, ImageSize);

        UnityEngine.Debug.Log("Done with creation of texture atlas.");

        // ----------------------------------------------------------
        // Terrain Generation
        // ----------------------------------------------------------
    }

// Update is called once per frame
void Update()
    {
        
    }
}
