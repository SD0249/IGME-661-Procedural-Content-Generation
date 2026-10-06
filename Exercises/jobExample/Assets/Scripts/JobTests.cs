using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Profiling;

[BurstCompile]
public struct DotProduct : IJob
{
    [ReadOnly]
    public NativeArray<float> v1;
    [ReadOnly]
    public NativeArray<float> v2;
    public NativeArray<float> result;
    public void Execute()
    {
        float tmpDotProduct = 0f;
        for (int i = 0; i < v1.Length; ++i) {
            tmpDotProduct += v1[i] * v2[i];
        }

        result[0] = tmpDotProduct;
    }
}

[BurstCompile]
public struct DotProduct2 : IJobParallelFor
{
    public NativeArray<float> result;
    [ReadOnly]
    public NativeArray<float> v1;
    [ReadOnly]
    public NativeArray<float> v2;
    [ReadOnly] 
    public int totalPartitions;
    public void Execute(int resultIndex)
    {
        int totalArraySize = v1.Length;
        int partitionSize = totalArraySize / totalPartitions;
        int minPartitionIndex = partitionSize * resultIndex;
        int maxPartitionIndex = partitionSize * (resultIndex + 1) - 1;
        float tmpDotProduct = 0f;
        for (int i = minPartitionIndex; i < maxPartitionIndex; ++i) {
            tmpDotProduct += v1[i] * v2[i];
        }

        result[resultIndex] = tmpDotProduct;
    }
}

public class JobTests : MonoBehaviour
{
    private const int ARRAY_SIZE = 500000;
    private const int PARTITIONS = 5;
    private int runs = 0;
    private NativeArray<float> mV1;
    private NativeArray<float> mV2;
    private NativeArray<float> mResult;
    public void Start()
    {
        mV1 = new NativeArray<float>(ARRAY_SIZE, Allocator.Persistent);
        mV2 = new NativeArray<float>(ARRAY_SIZE, Allocator.Persistent);
        mResult = new NativeArray<float>(PARTITIONS, Allocator.Persistent);
        for (int i = 0; i < PARTITIONS; i++)
        {
            mResult[i] = 0;
        }
       
        for (int i = 0; i < ARRAY_SIZE; i++)
        {
            mV1[i] = i;
            mV2[i] = 1;
        }

     
    }

    public void TestJobLocal(NativeArray<float> v1, NativeArray<float> v2, ref NativeArray<float> result)
    {
        float tmpDotProduct = 0;
        
        for (int i = 0; i < v1.Length; ++i) {
            tmpDotProduct += v1[i] * v2[i];
        }

        result[0] = tmpDotProduct;
    }
    
    public void OnDisable()
    {
        if (mV1.IsCreated)
        {
            mV1.Dispose();
        }

        if (mV2.IsCreated)
        {
            mV2.Dispose();
        }

        if (mResult.IsCreated)
        {
            mResult.Dispose();
        }
    }

    public void Update()
    {
        if (runs == 0)
        {
            var job = new DotProduct
            {
                v1 = mV1,
                v2 = mV2,
                result = mResult
            };

            JobHandle jobHandle = job.Schedule();
            jobHandle.Complete();
            
            var job2 = new DotProduct2
            {
                v1 = mV1,
                v2 = mV2,
                result = mResult,
                totalPartitions = PARTITIONS
            };

            JobHandle job2Handle = job2.Schedule(PARTITIONS, 1);
            job2Handle.Complete();

            
            Profiler.BeginSample("dot1");
            jobHandle = job.Schedule();
            jobHandle.Complete();
            Profiler.EndSample();
            Debug.Log("the result is : " + mResult[0]);

            Profiler.BeginSample("dot2");
            TestJobLocal(mV1, mV2, ref mResult);
            Profiler.EndSample();
            Debug.Log("the result is : " + mResult[0]);
            
            Profiler.BeginSample("dot3");
            job2Handle = job2.Schedule(PARTITIONS, 1);
            job2Handle.Complete();
            mResult[0] = mResult[0] + mResult[1] + mResult[2] + mResult[3] + mResult[4]; 
            Profiler.EndSample();
            Debug.Log("the result is : " + mResult[0]);
            runs = 1;
        }
        

    }
}

