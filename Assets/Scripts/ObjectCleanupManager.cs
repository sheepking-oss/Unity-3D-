using UnityEngine;
using System.Collections.Generic;

public class ObjectCleanupManager : MonoBehaviour
{
    public static ObjectCleanupManager Instance;

    [Header("Cleanup Settings")]
    public float cleanupInterval = 5f;
    public float maxObjectDistance = 100f;
    public float groundY = -20f;

    [Header("Pool Settings")]
    public bool checkPooledObjects = true;

    private float lastCleanupTime;
    private List<Transform> trackedObjects = new List<Transform>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (Time.time - lastCleanupTime > cleanupInterval)
        {
            PerformCleanup();
            lastCleanupTime = Time.time;
        }
    }

    void PerformCleanup()
    {
        CleanupOutOfBoundsObjects();
        CleanupInactivePoolObjects();
    }

    void CleanupOutOfBoundsObjects()
    {
        if (!checkPooledObjects) return;

        GameObject[] allObjects = FindObjectsOfType<GameObject>();

        foreach (var obj in allObjects)
        {
            if (obj == null) continue;
            if (obj.transform.parent == null) continue;

            if (obj.transform.position.y < groundY)
            {
                TryReturnToPool(obj);
                continue;
            }

            Banana banana = obj.GetComponent<Banana>();
            if (banana != null)
            {
                if (Vector3.Distance(obj.transform.position, Camera.main.transform.position) > maxObjectDistance)
                {
                    TryReturnToPool(obj);
                }
            }
        }
    }

    void TryReturnToPool(GameObject obj)
    {
        if (obj == null) return;

        IPooledObject pooledObj = obj.GetComponent<IPooledObject>();
        if (pooledObj != null)
        {
            Banana banana = obj.GetComponent<Banana>();
            if (banana != null && ObjectPoolManager.Instance != null)
            {
                if (ObjectPoolManager.Instance.HasPool(banana.poolName))
                {
                    ObjectPoolManager.Instance.ReturnToPool(banana.poolName, obj);
                    return;
                }
            }

            Target target = obj.GetComponent<Target>();
            if (target != null && ObjectPoolManager.Instance != null)
            {
                if (ObjectPoolManager.Instance.HasPool(target.poolName))
                {
                    ObjectPoolManager.Instance.ReturnToPool(target.poolName, obj);
                    return;
                }
            }

            PooledEffect effect = obj.GetComponent<PooledEffect>();
            if (effect != null && ObjectPoolManager.Instance != null)
            {
                if (ObjectPoolManager.Instance.HasPool(effect.poolName))
                {
                    ObjectPoolManager.Instance.ReturnToPool(effect.poolName, obj);
                    return;
                }
            }
        }

        if (obj.GetComponent<Banana>() != null ||
            obj.GetComponent<Target>() != null ||
            obj.GetComponent<PooledEffect>() != null)
        {
            Destroy(obj);
        }
    }

    void CleanupInactivePoolObjects()
    {
        if (ObjectPoolManager.Instance == null) return;

        ObjectPoolManager.Instance.ClearAllPools();
    }

    public void RegisterForCleanup(Transform obj)
    {
        if (!trackedObjects.Contains(obj))
        {
            trackedObjects.Add(obj);
        }
    }

    public void UnregisterFromCleanup(Transform obj)
    {
        if (trackedObjects.Contains(obj))
        {
            trackedObjects.Remove(obj);
        }
    }

    public void ForceCleanup()
    {
        PerformCleanup();
    }

    public void ClearAllTrackedObjects()
    {
        trackedObjects.Clear();
    }

    public string GetStatusReport()
    {
        string report = "=== Object Cleanup Manager Status ===\n";
        report += $"Tracked Objects: {trackedObjects.Count}\n";

        if (ObjectPoolManager.Instance != null)
        {
            report += "\n=== Pool Status ===\n";
            foreach (var pool in ObjectPoolManager.Instance.pools)
            {
                int active = ObjectPoolManager.Instance.GetActiveCount(pool.poolName);
                int pooled = ObjectPoolManager.Instance.GetPooledCount(pool.poolName);
                report += $"{pool.poolName}: Active={active}, Pooled={pooled}\n";
            }
        }

        return report;
    }
}
