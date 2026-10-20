using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

public class ComputeShaderTest : MonoBehaviour
{

    public int AmountToDouble = 16;
    
    // compute shader info and buffers
    public ComputeShader computeShader;
    private ComputeBuffer InputArray;
    private ComputeBuffer OutputArray;
    private List<int> mOriginalArray;
    private int[] mOutputArray;
    private bool shaderIsDone = false;
    GraphicsFence graphicsFence;

    // Start is called before the first frame update
    void Start()
    {
        // initialize original data arrays
        mOriginalArray = new List<int>(AmountToDouble);
        mOutputArray = new int[AmountToDouble];
        for (int i = 0; i < AmountToDouble; i++)
        {
            mOriginalArray.Add(i);
            Debug.Log("Input " + i + ": " + mOriginalArray[i]);
        }
        
        // set up the input and output buffers
        // notice how the input can be a List, Native array, or straight array
        InputArray = new ComputeBuffer(mOriginalArray.Count, Marshal.SizeOf(typeof(System.Int32)), ComputeBufferType.Default);
        InputArray.SetData(mOriginalArray);
        computeShader.SetBuffer(0, "InputArray", InputArray);
        
        // we make our output array a straight int array to more easily transfer data back
        OutputArray = new ComputeBuffer(mOriginalArray.Count, Marshal.SizeOf(typeof(System.Int32)), ComputeBufferType.Default);
        OutputArray.SetData(mOriginalArray);
        computeShader.SetBuffer(0, "OutputArray", OutputArray);
        
        // dispatch!
        computeShader.Dispatch(0, AmountToDouble / 8, 1, 1);
        graphicsFence = Graphics.CreateGraphicsFence(GraphicsFenceType.CPUSynchronisation, SynchronisationStageFlags.ComputeProcessing);
    }

    // Update is called once per frame
    void Update()
    {
        if (!shaderIsDone && graphicsFence.passed)
        {
            Debug.Log("computation is done!");
            OutputArray.GetData(mOutputArray);
            shaderIsDone = true;
            for (int i = 0; i < mOutputArray.Length; i++)
            {
                Debug.Log("Output " + i + ": " + mOutputArray[i]);
            }
            
            // remember to release the memory used by the buffers
            InputArray.Release();
            OutputArray.Release();
        }
       
    }
    
}
