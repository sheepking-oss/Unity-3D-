using UnityEngine;

public class Target : MonoBehaviour
{
    public int scoreValue = 10;
    public Color targetColor = Color.white;
    public GameObject destroyEffect;
    public float destroyEffectDuration = 2f;

    private TargetSpawner spawner;
    private Renderer targetRenderer;

    void Awake()
    {
        targetRenderer = GetComponent<Renderer>();
    }

    public void Initialize(int score, Color color, TargetSpawner targetSpawner)
    {
        scoreValue = score;
        targetColor = color;
        spawner = targetSpawner;

        if (targetRenderer != null)
        {
            targetRenderer.material.color = targetColor;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        Banana banana = collision.gameObject.GetComponent<Banana>();
        if (banana != null)
        {
            OnHit();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        Banana banana = other.gameObject.GetComponent<Banana>();
        if (banana != null)
        {
            OnHit();
        }
    }

    void OnHit()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(scoreValue);
        }

        if (spawner != null)
        {
            spawner.RemoveTarget(gameObject);
        }

        PlayDestroyEffect();
        Destroy(gameObject);
    }

    void PlayDestroyEffect()
    {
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

    void CreateDefaultEffect()
    {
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
}
