using System;
using UnityEngine;
using UnityEngine.UI;


public class ShowSDFImage : MonoBehaviour
{
    // Name of directory to get files from
    public int ImageSize = 64;
    public float RadiusSize = 0.5f;
    public GameObject image;
    
    SDFFunctions functions = new SDFFunctions();
    
    public void Start()
    {
        RawImage rawImage = image.GetComponent<RawImage>();
        if (rawImage != null)
        {
            rawImage.texture = functions.SetImagePixels(RadiusSize, ImageSize, ImageSize);
        }
        else
        {
            Debug.Log("raw image is null");
        }
        
    }

    public void Update()
    {
       
    }
}
