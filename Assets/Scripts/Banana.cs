using UnityEngine;

public class Banana : MonoBehaviour
{
    public float destroyDelay = 3f;
    public float maxLifetime = 10f;
    public float groundY = -10f;
    public GameObject hitEffect;

    private Rigidbody rb;
    private bool hasHit = false;
    private float spawnTime;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        spawnTime = Time.time;
    }

    void Update()
    {
        if (transform.position.y < groundY)
        {
            DestroyBanana();
        }

        if (Time.time - spawnTime > maxLifetime)
        {
            DestroyBanana();
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (hasHit) return;

        Target target = collision.gameObject.GetComponent<Target>();
        if (target != null)
        {
            hasHit = true;
            PlayHitEffect(collision.contacts[0].point);
            DestroyBanana();
            return;
        }

        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.layer == LayerMask.NameToLayer("Default"))
        {
            hasHit = true;
            PlayHitEffect(collision.contacts[0].point);
            Invoke("DestroyBanana", destroyDelay);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;

        Target target = other.gameObject.GetComponent<Target>();
        if (target != null)
        {
            hasHit = true;
            PlayHitEffect(transform.position);
            DestroyBanana();
        }
    }

    void PlayHitEffect(Vector3 position)
    {
        if (hitEffect != null)
        {
            GameObject effect = Instantiate(hitEffect, position, Quaternion.identity);
            Destroy(effect, 2f);
        }
    }

    void DestroyBanana()
    {
        Destroy(gameObject);
    }
}
