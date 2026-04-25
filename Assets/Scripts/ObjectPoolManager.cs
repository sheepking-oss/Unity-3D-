using UnityEngine;
using System.Collections.Generic;

public class ObjectPoolManager : MonoBehaviour
{
    public static ObjectPoolManager Instance;

    [System.Serializable]
    public class Pool
    {
        public string poolName;
        public GameObject prefab;
        public int initialSize = 5;
        public int maxSize = 20;
        public Transform parent;
    }

    public List<Pool> pools;
    private Dictionary<string, Queue<GameObject>> poolDictionary;
    private Dictionary<string, Pool> poolConfigs;
    private Dictionary<string, int> activeObjectCounts;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        InitializePools();
    }

    void InitializePools()
    {
        poolDictionary = new Dictionary<string, Queue<GameObject>>();
        poolConfigs = new Dictionary<string, Pool>();
        activeObjectCounts = new Dictionary<string, int>();

        foreach (var pool in pools)
        {
            if (pool.prefab == null) continue;

            Queue<GameObject> objectPool = new Queue<GameObject>();
            poolDictionary.Add(pool.poolName, objectPool);
            poolConfigs.Add(pool.poolName, pool);
            activeObjectCounts.Add(pool.poolName, 0);

            Transform poolParent = pool.parent;
            if (poolParent == null)
            {
                GameObject parentObj = new GameObject("Pool_" + pool.poolName);
                parentObj.transform.SetParent(transform);
                poolParent = parentObj.transform;
                pool.parent = poolParent;
            }

            for (int i = 0; i < pool.initialSize; i++)
            {
                GameObject obj = Instantiate(pool.prefab, poolParent);
                obj.SetActive(false);
                objectPool.Enqueue(obj);
            }
        }
    }

    public GameObject SpawnFromPool(string poolName, Vector3 position, Quaternion rotation)
    {
        if (!poolDictionary.ContainsKey(poolName))
        {
            Debug.LogWarning("Pool with name " + poolName + " doesn't exist.");
            return null;
        }

        Pool poolConfig = poolConfigs[poolName];
        Queue<GameObject> objectPool = poolDictionary[poolName];
        int activeCount = activeObjectCounts[poolName];

        if (objectPool.Count == 0)
        {
            if (activeCount >= poolConfig.maxSize)
            {
                Debug.LogWarning("Pool " + poolName + " has reached max size. Cannot spawn more objects.");
                return null;
            }

            GameObject newObj = Instantiate(poolConfig.prefab, position, rotation, poolConfig.parent);
            activeObjectCounts[poolName]++;
            return newObj;
        }

        GameObject obj = objectPool.Dequeue();
        obj.transform.position = position;
        obj.transform.rotation = rotation;
        obj.SetActive(true);
        activeObjectCounts[poolName]++;

        IPooledObject pooledObj = obj.GetComponent<IPooledObject>();
        if (pooledObj != null)
        {
            pooledObj.OnObjectSpawn();
        }

        return obj;
    }

    public void ReturnToPool(string poolName, GameObject obj)
    {
        if (!poolDictionary.ContainsKey(poolName))
        {
            Debug.LogWarning("Pool with name " + poolName + " doesn't exist. Destroying object.");
            Destroy(obj);
            return;
        }

        IPooledObject pooledObj = obj.GetComponent<IPooledObject>();
        if (pooledObj != null)
        {
            pooledObj.OnObjectReturn();
        }

        obj.SetActive(false);
        poolDictionary[poolName].Enqueue(obj);
        activeObjectCounts[poolName]--;
    }

    public bool HasPool(string poolName)
    {
        return poolDictionary != null && poolDictionary.ContainsKey(poolName);
    }

    public int GetActiveCount(string poolName)
    {
        if (activeObjectCounts != null && activeObjectCounts.ContainsKey(poolName))
        {
            return activeObjectCounts[poolName];
        }
        return 0;
    }

    public int GetPooledCount(string poolName)
    {
        if (poolDictionary != null && poolDictionary.ContainsKey(poolName))
        {
            return poolDictionary[poolName].Count;
        }
        return 0;
    }

    public void ClearPool(string poolName)
    {
        if (!poolDictionary.ContainsKey(poolName)) return;

        Queue<GameObject> objectPool = poolDictionary[poolName];
        while (objectPool.Count > 0)
        {
            GameObject obj = objectPool.Dequeue();
            if (obj != null)
            {
                Destroy(obj);
            }
        }
    }

    public void ClearAllPools()
    {
        if (poolDictionary == null) return;

        foreach (var poolName in poolDictionary.Keys)
        {
            ClearPool(poolName);
        }
    }
}

public interface IPooledObject
{
    void OnObjectSpawn();
    void OnObjectReturn();
}
