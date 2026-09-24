using System;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using System.Threading.Tasks;
using System.ComponentModel.Design.Serialization;
using System.Runtime.CompilerServices;
using JetBrains.Annotations;
using UnityEditor;

// NOTE: currently TextureUV isn't being saved outside of the program
// It would need to be saved to be used in a separate program.
[System.Serializable]
public struct TextureUV 
{
    public int nameID;
    public string textureType;  // This assumes the naming of texture file includes what biom it is
    public float pixelStartX;
    public float pixelStartY;
    public float pixelEndY;
    public float pixelEndX;
}

[System.Serializable]
public class TextureUVDataList
{
    public List<TextureUV> uvs = new List<TextureUV>();
}

public class TextureAtlas
{
    public static TextureAtlas instance = new TextureAtlas();
    int pixelWidth = 64;
    int pixelHeight = 64;
    public static int atlasHeight = 0;
    public static int atlasWidth = 0;
    public static Texture2D atlas;
    public static string[] names;
    public static string saveFilePath;

    public Texture2D CreateAtlasComponentData(string directoryName, string outputFileName, int imageSize)
    {
        // Assign save file path
        saveFilePath = "uvData.json";

        // take the image size into the function
        // assume all images are a power of 2 and square
        pixelWidth = imageSize;
        pixelHeight = imageSize;

        // Get all file names in this directory
        names = Directory.GetFiles(directoryName);

        // Debug: make sure we see the files
        //foreach(string s in images)
        //{
        //    Debug.Log(s);
        // }

        // we're going to assume our images are a power of 2 so we just
        // need to get the sqrt of the number of images and round up
        int squareRoot = Mathf.CeilToInt(Mathf.Sqrt(names.Length));
        int squareRootH = squareRoot;
        atlasWidth = squareRoot * pixelWidth;
        atlasHeight = squareRootH * pixelHeight;

        if (squareRoot * (squareRoot - 1) > names.Length)
        {
            squareRootH = squareRootH - 1;
            atlasHeight = squareRootH * pixelHeight;
        }

        // allocate space for the atlas and file data
        atlas = new Texture2D(atlasWidth, atlasHeight);
        atlas.filterMode = FilterMode.Point;
        atlas.wrapMode = TextureWrapMode.Clamp;
        byte[][] fileData = new byte[names.Length][];

        // read the file data in parallel
        Parallel.For(0, names.Length,
            index => { fileData[index] = File.ReadAllBytes(names[index]); });

        // Put all the images into the image file and write
        // all the texture data to the texture uv map list.
        int x1 = 0;
        int y1 = 0;
        Texture2D temp = new Texture2D(pixelWidth, pixelHeight);
        float pWidth = (float) pixelWidth;
        float pHeight = (float) pixelHeight;
        float aWidth = (float) atlas.width;
        float aHeight = (float) atlas.height;

        TextureUVDataList dataList = new TextureUVDataList();   // Initialize Data list wrapper

        for (int i = 0; i < names.Length; i++)
        {
            // Read existing data if file exists
            //if (File.Exists(saveFilePath))
            //{
            //    string jsonString = File.ReadAllText(saveFilePath);
            //    dataList = JsonUtility.FromJson<TextureUVDataList>(jsonString);
            //}

            float pixelStartX = ((x1 * pWidth) + 1) / aWidth;
            float pixelStartY = ((y1 * pHeight) + 1) / aHeight;
            float pixelEndX = ((x1 + 1) * pWidth - 1) / aWidth;
            float pixelEndY = ((y1 + 1) * pHeight - 1) / aHeight;
            TextureUV currentUVInfo = new TextureUV
            {
                nameID = i,
                textureType = names[i],
                pixelStartX = pixelStartX,
                pixelStartY = pixelStartY,
                pixelEndY = pixelEndY,
                pixelEndX = pixelEndX,
            };
            // textureUVs.Add(currentUVInfo);  // This won't be needed
            dataList.uvs.Add(currentUVInfo);

            temp.LoadImage(fileData[i]);
            atlas.SetPixels(x1 * pixelWidth, y1 * pixelHeight, pixelWidth, pixelHeight, temp.GetPixels());

            x1 = (x1 + 1) % squareRoot;
            if (x1 == 0)
            {
                y1++;
            }

        }

        // Write uvData into save file
        string serializedData = JsonUtility.ToJson(dataList, true);
        File.WriteAllText(saveFilePath, serializedData);
        Debug.Log($"Data saved to: {saveFilePath}");

        // Apply atlas
        atlas.alphaIsTransparency = true;
        atlas.Apply();

        // write the atlas out to a file
        // note that the default dir is usually the upper level project dir
        File.WriteAllBytes(outputFileName, atlas.EncodeToPNG());
        
        // write out the directory it should go into
        Debug.Log(Directory.GetCurrentDirectory() + "/" + outputFileName);

        return atlas;
    }

    // Loads UV coordinates from save file
    public TextureUVDataList LoadUVCoordinates() {

        TextureUVDataList savedUVs = new TextureUVDataList();

        if(File.Exists(saveFilePath))
        {
            // Converts all data from save file to string
            string data = File.ReadAllText(saveFilePath);
            savedUVs = JsonUtility.FromJson<TextureUVDataList>(data);
            Debug.Log("Saved UV data loaded.");
        }
        else    // Change for it to throw error if that is better design
        {
            Debug.LogWarning("Save File not found!");
        }
        
        return savedUVs;
    }

    // Given TextureUVDataList, returns a dictionary containing those textures. 
    // Can find certain textures using name of the files / Treated that data would not be null
    // IDEA: It would be nice if string/file name could be replaced with enums
    public Dictionary<string, TextureUV> CreateTextureTiles(TextureUVDataList data) {

        Dictionary<string, TextureUV> textureSets = new Dictionary<string, TextureUV>();

        for(int i = 0; i < data.uvs.Count; i++)
        {
            textureSets.Add(data.uvs[i].textureType, data.uvs[i]);    
            Debug.Log(textureSets[data.uvs[i].textureType].textureType);
        }

        Debug.Log("Dictionary Successfully Generated.");

        return textureSets;
    }

}
