using System;
using System.Collections.Generic;
using UnityEngine;

public class SDFFunctions
{
    int pixelWidth = 64;
    int pixelHeight = 64;
    public Texture2D image;
    private Vector2 center = new Vector2(0, 0);
    
    public Texture2D SetImagePixels(float radius, int imageHeight, int imageWidth)
    {

        // set the width and height of the image we're creating
        pixelHeight = imageHeight;
        pixelWidth = imageWidth;
        center = new Vector2(imageWidth/2.0f, imageHeight/2.0f);
        
        // allocate space for the atlas and file data
        image = new Texture2D(pixelWidth, pixelHeight);
        
        // set the values of the image here via the sdf
        for (int x = 0; x < pixelWidth; x++)
        {
            for (int y = 0; y < pixelHeight; y++)
            {
                Vector2 realPoint = new Vector2(x-center.x, y-center.y);
                Color color = SDFPentagon(radius, realPoint);
                // Color color = CircleSDF(radius, realPoint);
                image.SetPixel(x,y, color);
            }
        }

        // apply changes to the original image and set transparency
        image.alphaIsTransparency = true;
        image.Apply();

        return image;

    }

    // This method contains both a circle SDF AND the colorization of the sin of it.
    public Color CircleSDF(float radius, Vector2 pos)
    {
        Color color = Color.hotPink;
        float distance = pos.magnitude;
        
        // This is the SDF if you display it by itself
        float distance_from_origin = distance - radius;
        
        // you could take the sign of this function for this:
        float signOfDistance = Math.Sign(distance_from_origin);
        
        // If you take the sin wave of it, then it creates bands of the shape
        float sinOfDistance = (float)Math.Sin(distance_from_origin);
        
        // this sets up colors so we can see what we did
        if (distance_from_origin < 0)
        {
            if (sinOfDistance < 0)
            {
                color = Color.pink;
            }
            else
            {
                color = Color.deepPink;
            }
            
        }
        else
        {
            if (sinOfDistance < 0)
            {
                color = Color.blue;
            }
            else
            {
                color = Color.darkBlue;
            }
            
        }
        
        return color;
    }

    public Color SDFPentagon(float radius, Vector2 pos)
    {
        Color color = Color.blue;
        Vector3 k = new Vector3(0.809016994f,0.587785252f,0.726542528f);
        Vector2 point = new Vector2(Math.Abs(pos.x), pos.y);
        point -= 2.0f*Math.Min(Vector2.Dot(new Vector2(-k.x,k.y),point),0.0f)*new Vector2(-k.x,k.y);
        point -= 2.0f*Math.Min(Vector2.Dot(new Vector2( k.x,k.y),point),0.0f)*new Vector2( k.x,k.y);
        point -= new Vector2(Math.Clamp(point.x,-radius*k.z,radius*k.z),radius);
        float number = point.magnitude * Math.Sign(point.y);
        color = new Color(number, number, number, 1);
        return color;
    }
}
