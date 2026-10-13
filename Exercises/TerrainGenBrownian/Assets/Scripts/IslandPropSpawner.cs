using UnityEngine;
using System.Collections.Generic;

public class IslandPropSpawner : MonoBehaviour
{
    // Props to spawn
    public GameObject[] treePrefabs;
    public GameObject[] rockPrefabs;
    public GameObject[] boatPrefabs;

    // Spawn Limit per object
    public int treeCount = 150;
    public int rockCount = 40;
    public int boatCount = 3;

    // Placement Rules
    public LayerMask terrainLayer;
    public float minWaterHeight = 3.0f;
    public float maxSlopeAngle = 30.0f;

    // Ensure previously existing props are deleted & spawn props according to the rule
    public void ClearAndSpawnProps(float totalWorldWidth, float totalWorldDepth)
    {
        // Delete existing container object to clear old props
        Transform existingContainer = transform.Find("PropsContainer");
        if (existingContainer != null)
        {
            DestroyImmediate(existingContainer.gameObject);
        }

        // Fallback check - Clear any direct children just in case
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        // Create a fresh empty container object to group all spawned props
        GameObject containerGO = new GameObject("PropsContainer");
        containerGO.transform.SetParent(transform);

        // Spawn Groups using the container transform as the parent
        // Trees: Spawns strictly on land above water height with gentle slopes
        SpawnGroup(treePrefabs, treeCount, totalWorldWidth, totalWorldDepth, minWaterHeight + 2.0f, 60.0f, maxSlopeAngle, containerGO.transform);

        // Rocks: Spawns across both beaches and steep hillsides
        SpawnGroup(rockPrefabs, rockCount, totalWorldWidth, totalWorldDepth, 1.0f, 80.0f, 50.0f, containerGO.transform);

        // Boats: Spawns along shallow shorelines
        SpawnGroup(boatPrefabs, boatCount, totalWorldWidth, totalWorldDepth, 0.5f, minWaterHeight + 0.8f, 15.0f, containerGO.transform);
    }

    // Private function used to check whether this object should still be spawned and where
    private void SpawnGroup(GameObject[] prefabs, int targetCount, float width, float depth, float minHeight, float maxHeight, float maxAngle, Transform parentContainer)
    {
        if (prefabs == null || prefabs.Length == 0) return;

        int spawned = 0;
        int attempts = 0;

        while (spawned < targetCount && attempts < targetCount * 25)
        {
            attempts++;
            float rx = Random.Range(10f, width - 10f);
            float rz = Random.Range(10f, depth - 10f);

            // Raycast to find ground height and slope angle
            if (Physics.Raycast(new Vector3(rx, 200f, rz), Vector3.down, out RaycastHit hit, 300f, terrainLayer))
            {
                float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);

                // Check height and slope constraints
                if (hit.point.y >= minHeight && hit.point.y <= maxHeight && slopeAngle <= maxAngle)
                {
                    GameObject prefab = prefabs[Random.Range(0, prefabs.Length)];
                    Quaternion randomRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);

                    // Align boat rotation along shoreline normal
                    if (maxHeight <= minWaterHeight + 1.0f)
                    {
                        Vector3 forwardDirection = Vector3.Cross(hit.normal, Vector3.right);
                        if (forwardDirection != Vector3.zero)
                        {
                            randomRotation = Quaternion.LookRotation(forwardDirection, hit.normal);
                        }
                    }

                    // Instantiate prop parented directly to the clean container
                    GameObject prop = Instantiate(prefab, hit.point, randomRotation, parentContainer);

                    // Randomize scale for variety
                    float randomScale = Random.Range(0.85f, 1.25f);
                    prop.transform.localScale = Vector3.one * randomScale;

                    spawned++;
                }
            }
        }
    }
}