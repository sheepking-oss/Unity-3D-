using UnityEngine;
using System.Collections;

public class PooledEffect : MonoBehaviour, IPooledObject
{
    [Header("Effect Settings")]
    public string poolName = "Effect";
    public float autoReturnDelay = 2f;
    public bool stopOnReturn = true;

    private ParticleSystem[] particleSystems;
    private AudioSource[] audioSources;
    private bool isInPool = false;
    private Coroutine returnCoroutine;

    void Awake()
    {
        particleSystems = GetComponentsInChildren<ParticleSystem>(true);
        audioSources = GetComponentsInChildren<AudioSource>(true);
    }

    public void OnObjectSpawn()
    {
        isInPool = false;
        
        if (returnCoroutine != null)
        {
            StopCoroutine(returnCoroutine);
            returnCoroutine = null;
        }

        PlayAllEffects();

        if (autoReturnDelay > 0f)
        {
            returnCoroutine = StartCoroutine(ReturnToPoolAfterDelay(autoReturnDelay));
        }
    }

    public void OnObjectReturn()
    {
        isInPool = true;

        if (returnCoroutine != null)
        {
            StopCoroutine(returnCoroutine);
            returnCoroutine = null;
        }

        if (stopOnReturn)
        {
            StopAllEffects();
        }
    }

    void PlayAllEffects()
    {
        if (particleSystems != null)
        {
            foreach (var ps in particleSystems)
            {
                if (ps != null)
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.Play(true);
                }
            }
        }

        if (audioSources != null)
        {
            foreach (var audio in audioSources)
            {
                if (audio != null)
                {
                    audio.Stop();
                    audio.Play();
                }
            }
        }
    }

    void StopAllEffects()
    {
        if (particleSystems != null)
        {
            foreach (var ps in particleSystems)
            {
                if (ps != null)
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        if (audioSources != null)
        {
            foreach (var audio in audioSources)
            {
                if (audio != null)
                {
                    audio.Stop();
                }
            }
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

    public void SetColor(Color color)
    {
        if (particleSystems != null)
        {
            foreach (var ps in particleSystems)
            {
                if (ps != null)
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.startColor = color;
                }
            }
        }
    }

    public bool IsAvailable()
    {
        return !isInPool;
    }
}
