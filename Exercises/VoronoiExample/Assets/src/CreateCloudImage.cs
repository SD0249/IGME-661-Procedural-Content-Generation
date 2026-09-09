using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;
using Unity.Collections;

public class CreateCloudImage : MonoBehaviour
{
    public int RandomSeed;

    // Size of region map (Give value in inspector)
    public int Width;
    public int Depth;   // Because it is a height map

    // Fields needed to perform Perlin FBM Noise 
    public float Frequency = 1.0f;
    public float Amplitude = 0.5f;
    public float Lancunarity = 2.0f;
    public float Gain = 0.5f;
    public int Octaves = 8;
    public float Scale = 0.01f;

    public float NormalizeBias = 1.0f;

    public float cloudThreshold = 0.5f; 

    [Range(1.0f, 4.0f)]
    public float sharpness = 2.33f;

    // Image to store calculations
    public RawImage CloudImage;

    private NoiseAlgorithm mCloudNoise;

    // Internal Info
    private Texture2D mTexture;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // -- How does this work? --
        // since we're drawing quads we need an extra dimension of variables to account for
        // the end of the quad square. You can't make a quad if x or y are 1 otherwise and
        // you will always draw one less than the size put in for width and depth
        Width = Width + 1;
        Depth = Depth + 1;

        // create a height map using perlin noise and fractal brownian motion
        mCloudNoise = new NoiseAlgorithm();
        mCloudNoise.InitializeNoise(Width, Depth, RandomSeed);
        mCloudNoise.InitializePerlinNoise(Frequency, Amplitude, Octaves, 
            Lancunarity, Gain, Scale, NormalizeBias);
        NativeArray<float> cloudDensityMap = new NativeArray<float>((Width) * (Depth), Allocator.Persistent);
        mCloudNoise.setNoise(cloudDensityMap, 0, 0);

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
           }
        }

        // Draw clouds & combine the previous sky gradient
        for(int i = 0; i < Depth; i++)
        {
            for(int j = 0; j < Width; j++)
            {
                // Get previous sky gradient
                Color skyPixel = mTexture.GetPixel(j, i);
                // Clip to threshold
                float alpha = Mathf.Max(0, cloudDensityMap[index] - cloudThreshold) / (1.0f - cloudThreshold);
                // Raise to a power to sharpen cloud edges
                float withAlpha = Mathf.Pow(alpha, sharpness);
                Color cloudColor = new Color(1, 1, 1, 1);
                Color skyColor = skyPixel * (1 - withAlpha) + cloudColor * withAlpha;   // Combine - Linearly interpolate sky & cloud color
                mTexture.SetPixel(j, i, skyColor);
                index++;
            }
        }
        

        // Assign Texture to Raw Image
        mTexture.alphaIsTransparency = true;
        mTexture.Apply();
        CloudImage.texture = mTexture;

        // Free memory
        cloudDensityMap.Dispose();

        NoiseAlgorithm.OnExit();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
