using UnityEngine;

public static class Noise
{
    public enum NormalizeMode
    {
        Local,      
        Global
    }

    // Gain is equal to 'persistance'
    public static float [,] GenerateNoiseMap(int mapWidth, int mapHeight, int seed, float scale, int octaves, float persistance, float lancunarity, Vector2 offset, NormalizeMode normalizeMode) {
        float[,] noiseMap = new float[mapWidth, mapHeight];

        System.Random prng = new System.Random(seed);
        Vector2[] octaveOffsets = new Vector2[octaves];

        float maxPossibleHeight = 0;        // Estimate of max height for normalizing
        float amplitude = 1;
        float frequency = 1;

        for(int i = 0; i < octaves; i++) {
            float offsetX = prng.Next(-100000, 100000) + offset.x;
            float offsetY = prng.Next(-100000, 100000) + offset.y;
            octaveOffsets [i] = new Vector2 (offsetX, offsetY);
            maxPossibleHeight += amplitude;
            amplitude *= persistance;
        }

        if(scale <= 0) {
            scale = 0.0001f;
        }

        float maxLocalNoiseHeight = float.MinValue;
        float minLocalNoiseHeight = float.MaxValue;

        float halfWidth = mapWidth / 2f;
        float halfHeight = mapHeight / 2f;

        for(int y = 0; y < mapHeight; y++) {
            for(int x = 0; x < mapWidth; x++) {

                float noiseHeight = 0;
                amplitude = 1;
                frequency = 1;

                for(int i = 0; i < octaves; i++) {
                    float sampleX = (x - halfWidth + octaveOffsets[i].x) / scale * frequency;
                    float sampleY = (y - halfHeight + octaveOffsets[i].y) / scale * frequency ;

                    float perlinValue = Mathf.PerlinNoise(sampleX, sampleY) * 2 - 1; // Range of -1 to 1
                    noiseHeight += perlinValue * amplitude;

                    amplitude *= persistance;   // How much influence you want the smaller details to have each octave
                    frequency *= lancunarity;   // How much detailed the features will grow each octave
                }

                if (noiseHeight > maxLocalNoiseHeight) {
                    maxLocalNoiseHeight = noiseHeight;
                } else if(noiseHeight < minLocalNoiseHeight) {
                    minLocalNoiseHeight = noiseHeight;
                }
                noiseMap[x, y] = noiseHeight;
            }
        }

        // Normalizing Noise Map - Returns value between 0 to 1
        for(int y = 0; y < mapHeight; y++) {
            for(int x = 0; x < mapWidth; x++) {
                if(normalizeMode == NormalizeMode.Local)
                {
                    // Preferred if not using endless terrain system! 
                    // (Every map differs in max & min height after changing where the octave offset affects the points)
                    noiseMap[x, y] = Mathf.InverseLerp(minLocalNoiseHeight, maxLocalNoiseHeight, noiseMap[x, y]);
                } else // However if map is generated chunk by chunk, there needs to be an estimate of what the maximum and minimum would be
                {
                    // This step diminishes a lot of noise map values bc the difference between noisemap value & maxPossibleHeight is huge
                    // Solution --> Divide the maxPossibleHeight to be smaller? 
                    // Reverse Action we did on noiseMap(changing its range to -1 - 1) and normalize
                    float normalizedHeight = (noiseMap[x, y] + 1) / (2f * maxPossibleHeight/2f);    
                    noiseMap[x, y] = Mathf.Clamp(normalizedHeight, 0f, int.MaxValue);
                }
            }
        }

        return noiseMap;
    }
}
