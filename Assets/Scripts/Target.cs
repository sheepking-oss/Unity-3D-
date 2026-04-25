using UnityEngine;
using System.Collections;

public class Target : MonoBehaviour, IPooledObject
{
    [Header("Pool Settings")]
    public string poolName = "Target";

    [Header("Target Settings")]
    public int scoreValue = 10;
    public Color targetColor = Color.white;
    public GameObject destroyEffect;
    public float destroyEffectDuration = 2f;

    [Header("Collision Settings")]
    public bool useEnhancedCollision = true;
    public float collisionPadding = 0.1f;
    public LayerMask detectionLayerMask;

    [Header("Effects Pool")]
    public string destroyEffectPoolName = "DestroyEffect";

    private TargetSpawner spawner;
    private Renderer targetRenderer;
    private Collider col;
    private Rigidbody rb;
    private Vector3 originalScale;
    private bool isInPool = false;
    private bool hasBeenHit = false;
    private Collider enhancedCollider;

    void Awake()
    {
        targetRenderer = GetComponent<Renderer>();
        col = GetComponent<Collider>();
        rb = GetComponent<Rigidbody>();
        originalScale = transform.localScale;

        if (detectionLayerMask == 0)
        {
            detectionLayerMask = LayerMask.GetMask("Default");
        }
    }

    public void OnObjectSpawn()
    {
        isInPool = false;
        hasBeenHit = false;

        if (col != null)
        {
            col.enabled = true;
            col.isTrigger = false;
        }

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        transform.localScale = originalScale;
        transform.rotation = Quaternion.identity;

        if (useEnhancedCollision)
        {
            EnsureEnhancedCollider();
        }
    }

    public void OnObjectReturn()
    {
        isInPool = true;
        hasBeenHit = true;

        if (col != null)
        {
            col.enabled = false;
        }

        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
    }

    void EnsureEnhancedCollider()
    {
        if (enhancedCollider != null)
        {
            enhancedCollider.enabled = true;
            return;
        }

        if (col == null) return;

        Bounds bounds = col.bounds;
        Vector3 center = bounds.center;
        Vector3 size = bounds.size;

        size.x += collisionPadding * 2f;
        size.y += collisionPadding * 2f;
        size.z += collisionPadding * 2f;

        GameObject colliderObj = new GameObject("EnhancedCollider");
        colliderObj.transform.SetParent(transform);
        colliderObj.transform.localPosition = Vector3.zero;
        colliderObj.transform.localRotation = Quaternion.identity;

        BoxCollider boxCollider = colliderObj.AddComponent<BoxCollider>();
        boxCollider.center = center - transform.position;
        boxCollider.size = size;
        boxCollider.isTrigger = false;

        enhancedCollider = boxCollider;
    }

    public void Initialize(int score, Color color, TargetSpawner targetSpawner)
    {
        scoreValue = score;
        targetColor = color;
        spawner = targetSpawner;

        if (targetRenderer != null)
        {
            Material mat = targetRenderer.material;
            if (mat != null)
            {
                mat.color = targetColor;
            }
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (isInPool || hasBeenHit) return;

        Banana banana = collision.gameObject.GetComponent<Banana>();
        if (banana != null)
        {
            OnHit();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (isInPool || hasBeenHit) return;

        Banana banana = other.gameObject.GetComponent<Banana>();
        if (banana != null)
        {
            OnHit();
        }
    }

    public void OnHit()
    {
        if (hasBeenHit || isInPool) return;

        hasBeenHit = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(scoreValue);
        }

        if (spawner != null)
        {
            spawner.RemoveTarget(gameObject);
        }

        PlayDestroyEffect();
        ReturnToPool();
    }

    void PlayDestroyEffect()
    {
        if (!string.IsNullOrEmpty(destroyEffectPoolName) && ObjectPoolManager.Instance != null)
        {
            if (ObjectPoolManager.Instance.HasPool(destroyEffectPoolName))
            {
                GameObject effect = ObjectPoolManager.Instance.SpawnFromPool(
                    destroyEffectPoolName,
                    transform.position,
                    transform.rotation
                );

                if (effect != null)
                {
                    ParticleSystem ps = effect.GetComponent<ParticleSystem>();
                    if (ps != null)
                    {
                        ParticleSystem.MainModule main = ps.main;
                        main.startColor = targetColor;
                    }

                    StartCoroutine(ReturnEffectToPoolAfterDelay(effect, destroyEffectPoolName, destroyEffectDuration));
                }
                return;
            }
        }

        if (destroyEffect != null)
        {
            GameObject effect = Instantiate(destroyEffect, transform.position, transform.rotation);
            Destroy(effect, destroyEffectDuration);
        }
        else
        {
            CreateDefaultEffect();
        }
    }

    IEnumerator ReturnEffectToPoolAfterDelay(GameObject effect, string effectPoolName, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (effect != null && ObjectPoolManager.Instance != null)
        {
            ObjectPoolManager.Instance.ReturnToPool(effectPoolName, effect);
        }
    }

    void CreateDefaultEffect()
    {
        if (!string.IsNullOrEmpty(destroyEffectPoolName) && ObjectPoolManager.Instance != null)
        {
            return;
        }

        GameObject effect = new GameObject("DestroyEffect");
        effect.transform.position = transform.position;

        ParticleSystem particleSystem = effect.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particleSystem.main;
        main.startColor = targetColor;
        main.startSize = 0.3f;
        main.startSpeed = 3f;
        main.gravityModifier = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = particleSystem.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 20) });

        ParticleSystem.ShapeModule shape = particleSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.5f;

        particleSystem.Play();
        Destroy(effect, 2f);
    }

    void ReturnToPool()
    {
        if (isInPool) return;

        if (enhancedCollider != null)
        {
            enhancedCollider.enabled = false;
        }

        if (ObjectPoolManager.Instance != null && ObjectPoolManager.Instance.HasPool(poolName))
        {
            ObjectPoolManager.Instance.ReturnToPool(poolName, gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public bool IsAvailable()
    {
        return !isInPool && !hasBeenHit;
    }

    void OnDrawGizmosSelected()
    {
        if (col != null && useEnhancedCollision)
        {
            Gizmos.color = Color.green;
            Bounds bounds = col.bounds;
            Vector3 size = bounds.size;
            size.x += collisionPadding * 2f;
            size.y += collisionPadding * 2f;
            size.z += collisionPadding * 2f;

            Gizmos.DrawWireCube(bounds.center, size);
        }
    }
}
