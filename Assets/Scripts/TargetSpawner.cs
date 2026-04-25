using UnityEngine;
using System.Collections.Generic;

public class TargetSpawner : MonoBehaviour
{
    [System.Serializable]
    public class TargetType
    {
        public GameObject prefab;
        public int scoreValue;
        public float spawnWeight = 1f;
        public Color targetColor;
    }

    public List<TargetType> targetTypes;
    public Transform spawnAreaCenter;
    public float spawnAreaWidth = 10f;
    public float spawnAreaHeight = 5f;
    public float spawnAreaDepth = 10f;
    public int maxTargets = 5;
    public float spawnInterval = 3f;

    private List<GameObject> activeTargets = new List<GameObject>();
    private float lastSpawnTime;

    void Start()
    {
        lastSpawnTime = -spawnInterval;
        SpawnInitialTargets();
    }

    void Update()
    {
        if (activeTargets.Count < maxTargets && Time.time - lastSpawnTime > spawnInterval)
        {
            SpawnTarget();
        }
    }

    void SpawnInitialTargets()
    {
        int initialCount = Mathf.Min(2, maxTargets);
        for (int i = 0; i < initialCount; i++)
        {
            SpawnTarget();
        }
    }

    void SpawnTarget()
    {
        if (targetTypes.Count == 0) return;

        TargetType selectedType = SelectTargetType();
        if (selectedType == null || selectedType.prefab == null) return;

        Vector3 spawnPosition = GetRandomSpawnPosition();
        GameObject newTarget = Instantiate(selectedType.prefab, spawnPosition, Quaternion.identity);
        
        Target targetScript = newTarget.GetComponent<Target>();
        if (targetScript != null)
        {
            targetScript.Initialize(selectedType.scoreValue, selectedType.targetColor, this);
        }

        activeTargets.Add(newTarget);
        lastSpawnTime = Time.time;
    }

    TargetType SelectTargetType()
    {
        float totalWeight = 0f;
        foreach (var targetType in targetTypes)
        {
            totalWeight += targetType.spawnWeight;
        }

        float randomValue = Random.Range(0f, totalWeight);
        float currentWeight = 0f;

        foreach (var targetType in targetTypes)
        {
            currentWeight += targetType.spawnWeight;
            if (randomValue <= currentWeight)
            {
                return targetType;
            }
        }

        return targetTypes[0];
    }

    Vector3 GetRandomSpawnPosition()
    {
        if (spawnAreaCenter == null)
        {
            return transform.position;
        }

        Vector3 center = spawnAreaCenter.position;
        float halfWidth = spawnAreaWidth / 2f;
        float halfHeight = spawnAreaHeight / 2f;
        float halfDepth = spawnAreaDepth / 2f;

        float randomX = Random.Range(-halfWidth, halfWidth);
        float randomY = Random.Range(0f, halfHeight);
        float randomZ = Random.Range(-halfDepth, halfDepth);

        return new Vector3(center.x + randomX, center.y + randomY, center.z + randomZ);
    }

    public void RemoveTarget(GameObject target)
    {
        if (activeTargets.Contains(target))
        {
            activeTargets.Remove(target);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (spawnAreaCenter == null) return;

        Gizmos.color = Color.yellow;
        Vector3 center = spawnAreaCenter.position;
        Vector3 size = new Vector3(spawnAreaWidth, spawnAreaHeight, spawnAreaDepth);
        Gizmos.DrawWireCube(center + new Vector3(0, spawnAreaHeight / 2, 0), size);
    }
}
