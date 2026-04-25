using UnityEngine;
using System.Collections.Generic;

public class TargetSpawner : MonoBehaviour
{
    [System.Serializable]
    public class TargetType
    {
        public string typeName = "Default";
        public GameObject prefab;
        public int scoreValue = 10;
        public float spawnWeight = 1f;
        public Color targetColor = Color.white;
        public int initialPoolSize = 3;
        public int maxPoolSize = 10;
    }

    [Header("Pool Settings")]
    public bool useObjectPool = true;

    [Header("Target Types")]
    public List<TargetType> targetTypes;

    [Header("Spawn Area")]
    public Transform spawnAreaCenter;
    public float spawnAreaWidth = 10f;
    public float spawnAreaHeight = 5f;
    public float spawnAreaDepth = 10f;

    [Header("Spawn Settings")]
    public int maxTargets = 5;
    public float spawnInterval = 3f;
    public float minSpawnInterval = 1f;

    private List<GameObject> activeTargets = new List<GameObject>();
    private float lastSpawnTime;
    private Dictionary<string, string> typeToPoolMap = new Dictionary<string, string>();
    private bool poolsInitialized = false;

    void Start()
    {
        lastSpawnTime = -spawnInterval;
        
        if (useObjectPool)
        {
            InitializePools();
        }
        
        SpawnInitialTargets();
    }

    void InitializePools()
    {
        if (ObjectPoolManager.Instance == null)
        {
            Debug.LogWarning("ObjectPoolManager not found. Falling back to traditional spawning.");
            useObjectPool = false;
            return;
        }

        for (int i = 0; i < targetTypes.Count; i++)
        {
            TargetType type = targetTypes[i];
            if (type.prefab == null) continue;

            string poolName = "Target_" + type.typeName + "_" + i;

            if (!ObjectPoolManager.Instance.HasPool(poolName))
            {
                ObjectPoolManager.Pool poolConfig = new ObjectPoolManager.Pool
                {
                    poolName = poolName,
                    prefab = type.prefab,
                    initialSize = type.initialPoolSize,
                    maxSize = type.maxPoolSize
                };

                ObjectPoolManager.Instance.pools.Add(poolConfig);
            }

            typeToPoolMap[type.typeName] = poolName;
        }

        poolsInitialized = true;
    }

    void Update()
    {
        float currentInterval = Mathf.Lerp(spawnInterval, minSpawnInterval, GetDifficultyFactor());
        
        if (activeTargets.Count < maxTargets && Time.time - lastSpawnTime > currentInterval)
        {
            SpawnTarget();
        }
    }

    float GetDifficultyFactor()
    {
        if (GameManager.Instance != null)
        {
            float elapsed = GameManager.Instance.gameDuration - GameManager.Instance.GameTime;
            return Mathf.Clamp01(elapsed / GameManager.Instance.gameDuration);
        }
        return 0f;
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
        GameObject newTarget = null;

        if (useObjectPool && ObjectPoolManager.Instance != null)
        {
            string poolName;
            if (typeToPoolMap.TryGetValue(selectedType.typeName, out poolName))
            {
                newTarget = ObjectPoolManager.Instance.SpawnFromPool(
                    poolName,
                    spawnPosition,
                    Quaternion.identity
                );
            }
        }

        if (newTarget == null)
        {
            newTarget = Instantiate(selectedType.prefab, spawnPosition, Quaternion.identity);
        }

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
            if (targetType.prefab != null)
            {
                totalWeight += targetType.spawnWeight;
            }
        }

        if (totalWeight <= 0f) return null;

        float randomValue = Random.Range(0f, totalWeight);
        float currentWeight = 0f;

        foreach (var targetType in targetTypes)
        {
            if (targetType.prefab == null) continue;

            currentWeight += targetType.spawnWeight;
            if (randomValue <= currentWeight)
            {
                return targetType;
            }
        }

        foreach (var targetType in targetTypes)
        {
            if (targetType.prefab != null) return targetType;
        }

        return null;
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

    public void ClearAllTargets()
    {
        for (int i = activeTargets.Count - 1; i >= 0; i--)
        {
            GameObject target = activeTargets[i];
            if (target != null)
            {
                Target targetScript = target.GetComponent<Target>();
                if (targetScript != null)
                {
                    targetScript.OnObjectReturn();
                }
                Destroy(target);
            }
        }
        activeTargets.Clear();
    }

    public int GetActiveTargetCount()
    {
        return activeTargets.Count;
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
