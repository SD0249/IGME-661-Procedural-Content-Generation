using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;

public class CreateCloudImage : MonoBehaviour
{
    public int RandomSeed;

    // Size of region map (Give value in inspector)
    public int Width;
    public int Depth;

    // Image to store calculations
    public RawImage CloudImage;

    private NoiseAlgorithm mTerrainNoise;

    // Internal Info
    private Texture2D mTexture;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // since we're drawing quads we need an extra dimension of variables to account for
        // the end of the quad square. You can't make a quad if x or y are 1 otherwise and
        // you will always draw one less than the size put in for width and depth
        Width = Width + 1;
        Depth = Depth + 1;

        // create a height map using perlin noise and fractal brownian motion
        mTerrainNoise = new NoiseAlgorithm();
        mTerrainNoise.InitializeNoise(Width, Depth, RandomSeed);
        // mTerrainNoise.InitializePerlinNoise();

        // Make Gradient Image that looks like a sky
        mTexture = new Texture2D(Width, Depth);
        int index = 0;
        for(int i = 0; i < Depth; i++)
        {
            for (int j = 0; j < Width; j++)
            {
                float colorAmount = i / (float)Width;
                Color sky = Color.cornflowerBlue * colorAmount + Color.white * (1.0f - colorAmount);
                mTexture.SetPixel(j, i, sky);
                index++;
            }
        }

        mTexture.alphaIsTransparency = true;
        mTexture.Apply();
        CloudImage.texture = mTexture;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
