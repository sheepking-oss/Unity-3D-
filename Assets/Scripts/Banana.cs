using UnityEngine;
using System.Collections;

public class Banana : MonoBehaviour, IPooledObject
{
    [Header("Pool Settings")]
    public string poolName = "Banana";

    [Header("Banana Settings")]
    public float destroyDelay = 3f;
    public float maxLifetime = 10f;
    public float groundY = -10f;
    public float outOfBoundsDistance = 50f;

    [Header("Collision Settings")]
    public float minVelocityForRaycast = 5f;
    public float raycastDistanceMultiplier = 1.5f;
    public float collisionRadius = 0.1f;
    public LayerMask targetLayerMask;

    [Header("Effects")]
    public string hitEffectPoolName = "HitEffect";
    public GameObject hitEffect;

    private Rigidbody rb;
    private Collider col;
    private bool hasHit = false;
    private float spawnTime;
    private Vector3 originalScale;
    private Transform throwPoint;
    private bool isInPool = false;
    private Coroutine returnCoroutine;
    private Vector3 lastFramePosition;
    private bool isLaunched = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        originalScale = transform.localScale;

        if (targetLayerMask == 0)
        {
            targetLayerMask = LayerMask.GetMask("Default");
        }
    }

    public void OnObjectSpawn()
    {
        isInPool = false;
        hasHit = false;
        isLaunched = false;
        spawnTime = Time.time;
        lastFramePosition = transform.position;

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        if (col != null)
        {
            col.enabled = true;
            col.isTrigger = false;
        }

        transform.localScale = originalScale;
        transform.rotation = Quaternion.identity;

        if (returnCoroutine != null)
        {
            StopCoroutine(returnCoroutine);
            returnCoroutine = null;
        }
    }

    public void OnObjectReturn()
    {
        isInPool = true;
        hasHit = true;
        isLaunched = false;

        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        if (col != null)
        {
            col.enabled = false;
        }

        if (returnCoroutine != null)
        {
            StopCoroutine(returnCoroutine);
            returnCoroutine = null;
        }
    }

    void Update()
    {
        if (isInPool || hasHit) return;

        if (transform.position.y < groundY)
        {
            ReturnToPool();
            return;
        }

        if (throwPoint != null)
        {
            float distance = Vector3.Distance(transform.position, throwPoint.position);
            if (distance > outOfBoundsDistance)
            {
                ReturnToPool();
                return;
            }
        }

        if (Time.time - spawnTime > maxLifetime)
        {
            ReturnToPool();
        }
    }

    void FixedUpdate()
    {
        if (isInPool || hasHit || !isLaunched) return;

        PerformRaycastCollisionCheck();
        lastFramePosition = transform.position;
    }

    void PerformRaycastCollisionCheck()
    {
        if (rb == null) return;

        Vector3 currentPosition = transform.position;
        Vector3 velocity = rb.velocity;
        float speed = velocity.magnitude;

        if (speed < minVelocityForRaycast) return;

        Vector3 direction = velocity.normalized;
        float raycastDistance = speed * Time.fixedDeltaTime * raycastDistanceMultiplier + collisionRadius * 2f;

        RaycastHit hit;

        if (Physics.SphereCast(
            currentPosition,
            collisionRadius,
            direction,
            out hit,
            raycastDistance,
            targetLayerMask,
            QueryTriggerInteraction.Ignore))
        {
            HandleRaycastHit(hit);
            return;
        }

        if (Physics.Linecast(
            lastFramePosition,
            currentPosition,
            out hit,
            targetLayerMask,
            QueryTriggerInteraction.Ignore))
        {
            HandleRaycastHit(hit);
        }
    }

    void HandleRaycastHit(RaycastHit hit)
    {
        Target target = hit.collider.gameObject.GetComponent<Target>();
        if (target != null && !hasHit)
        {
            hasHit = true;

            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }

            transform.position = hit.point;

            PlayHitEffect(hit.point);
            target.OnHit();
            ReturnToPool();
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (isInPool || hasHit) return;

        Target target = collision.gameObject.GetComponent<Target>();
        if (target != null)
        {
            hasHit = true;
            PlayHitEffect(collision.contacts[0].point);
            ReturnToPool();
            return;
        }

        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.layer == LayerMask.NameToLayer("Default"))
        {
            hasHit = true;
            PlayHitEffect(collision.contacts[0].point);
            returnCoroutine = StartCoroutine(ReturnToPoolAfterDelay(destroyDelay));
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (isInPool || hasHit) return;

        Target target = other.gameObject.GetComponent<Target>();
        if (target != null)
        {
            hasHit = true;
            PlayHitEffect(transform.position);
            ReturnToPool();
        }
    }

    void PlayHitEffect(Vector3 position)
    {
        if (!string.IsNullOrEmpty(hitEffectPoolName) && ObjectPoolManager.Instance != null)
        {
            if (ObjectPoolManager.Instance.HasPool(hitEffectPoolName))
            {
                GameObject effect = ObjectPoolManager.Instance.SpawnFromPool(hitEffectPoolName, position, Quaternion.identity);
                if (effect != null)
                {
                    StartCoroutine(ReturnEffectToPoolAfterDelay(effect, hitEffectPoolName, 2f));
                }
                return;
            }
        }

        if (hitEffect != null)
        {
            GameObject effect = Instantiate(hitEffect, position, Quaternion.identity);
            Destroy(effect, 2f);
        }
    }

    IEnumerator ReturnEffectToPoolAfterDelay(GameObject effect, string poolName, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (effect != null && ObjectPoolManager.Instance != null)
        {
            ObjectPoolManager.Instance.ReturnToPool(poolName, effect);
        }
    }

    IEnumerator ReturnToPoolAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        ReturnToPool();
    }

    void ReturnToPool()
    {
        if (isInPool) return;

        if (ObjectPoolManager.Instance != null && ObjectPoolManager.Instance.HasPool(poolName))
        {
            ObjectPoolManager.Instance.ReturnToPool(poolName, gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SetThrowPoint(Transform point)
    {
        throwPoint = point;
    }

    public void Launch(Vector3 force)
    {
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.AddForce(force, ForceMode.Impulse);
            isLaunched = true;
            lastFramePosition = transform.position;
        }
    }

    public bool IsAvailable()
    {
        return !isInPool && !hasHit;
    }

    void OnDrawGizmos()
    {
        if (rb != null && isLaunched && !hasHit)
        {
            Gizmos.color = Color.yellow;
            float speed = rb.velocity.magnitude;
            if (speed > minVelocityForRaycast)
            {
                Vector3 direction = rb.velocity.normalized;
                float raycastDistance = speed * Time.fixedDeltaTime * raycastDistanceMultiplier + collisionRadius * 2f;
                Gizmos.DrawLine(transform.position, transform.position + direction * raycastDistance);
                Gizmos.DrawWireSphere(transform.position, collisionRadius);
            }
        }
    }
}
