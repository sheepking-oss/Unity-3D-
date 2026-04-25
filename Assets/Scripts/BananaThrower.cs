using UnityEngine;
using System.Collections;

public class BananaThrower : MonoBehaviour
{
    [Header("Pool Settings")]
    public string bananaPoolName = "Banana";
    public int maxActiveBananas = 5;

    [Header("Throw Settings")]
    public Transform throwPoint;
    public float maxForce = 20f;
    public float forceMultiplier = 0.1f;
    public float throwCooldown = 1f;
    public float minThrowForce = 2f;

    [Header("References")]
    public TrajectoryPredictor trajectoryPredictor;

    private Vector3 mouseStartPos;
    private Vector3 mouseEndPos;
    private bool isAiming = false;
    private GameObject currentBanana;
    private Banana currentBananaScript;
    private bool canThrow = true;
    private float lastThrowTime = 0f;
    private Coroutine cooldownCoroutine;

    void Start()
    {
        SpawnNewBanana();
    }

    void Update()
    {
        if (!canThrow && Time.time - lastThrowTime > throwCooldown)
        {
            canThrow = true;
        }

        if (Input.GetMouseButtonDown(0) && canThrow && currentBanana != null)
        {
            StartAim();
        }

        if (Input.GetMouseButton(0) && isAiming)
        {
            UpdateAim();
        }

        if (Input.GetMouseButtonUp(0) && isAiming)
        {
            ThrowBanana();
        }
    }

    void StartAim()
    {
        if (currentBanana == null) return;

        isAiming = true;
        mouseStartPos = Input.mousePosition;

        if (trajectoryPredictor != null)
        {
            trajectoryPredictor.ShowTrajectory();
        }
    }

    void UpdateAim()
    {
        if (currentBanana == null) return;

        mouseEndPos = Input.mousePosition;
        Vector3 force = CalculateForce();

        if (trajectoryPredictor != null && throwPoint != null)
        {
            trajectoryPredictor.PredictTrajectory(throwPoint.position, force);
        }
    }

    Vector3 CalculateForce()
    {
        Vector3 mouseDelta = mouseStartPos - mouseEndPos;
        float forceMagnitude = Mathf.Clamp(mouseDelta.magnitude * forceMultiplier, 0, maxForce);

        Vector3 forceDirection = new Vector3(mouseDelta.x, Mathf.Abs(mouseDelta.y), mouseDelta.y);
        forceDirection = Camera.main.transform.TransformDirection(forceDirection);
        forceDirection.y = Mathf.Abs(forceDirection.y);

        return forceDirection.normalized * forceMagnitude;
    }

    void ThrowBanana()
    {
        isAiming = false;

        Vector3 force = CalculateForce();

        if (force.magnitude < minThrowForce)
        {
            if (trajectoryPredictor != null)
            {
                trajectoryPredictor.HideTrajectory();
            }
            return;
        }

        int activeCount = ObjectPoolManager.Instance != null ?
            ObjectPoolManager.Instance.GetActiveCount(bananaPoolName) : 0;

        if (activeCount >= maxActiveBananas)
        {
            Debug.LogWarning("Too many active bananas! Cannot throw.");
            if (trajectoryPredictor != null)
            {
                trajectoryPredictor.HideTrajectory();
            }
            return;
        }

        if (currentBanana != null && currentBananaScript != null)
        {
            currentBananaScript.Launch(force);
            currentBananaScript.SetThrowPoint(throwPoint);
        }

        if (trajectoryPredictor != null)
        {
            trajectoryPredictor.HideTrajectory();
        }

        canThrow = false;
        lastThrowTime = Time.time;

        cooldownCoroutine = StartCoroutine(SpawnBananaAfterDelay(throwCooldown));
    }

    IEnumerator SpawnBananaAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        SpawnNewBanana();
    }

    void SpawnNewBanana()
    {
        if (throwPoint == null) return;

        if (ObjectPoolManager.Instance != null && ObjectPoolManager.Instance.HasPool(bananaPoolName))
        {
            currentBanana = ObjectPoolManager.Instance.SpawnFromPool(
                bananaPoolName,
                throwPoint.position,
                throwPoint.rotation
            );

            if (currentBanana != null)
            {
                currentBananaScript = currentBanana.GetComponent<Banana>();
                if (currentBananaScript != null)
                {
                    currentBananaScript.SetThrowPoint(throwPoint);
                }
            }
        }
        else
        {
            Debug.LogWarning("ObjectPoolManager not found or Banana pool not configured!");
        }
    }

    public bool CanThrow()
    {
        return canThrow && currentBanana != null;
    }

    public float GetCooldownProgress()
    {
        if (canThrow) return 1f;
        return Mathf.Clamp01((Time.time - lastThrowTime) / throwCooldown);
    }

    void OnDestroy()
    {
        if (cooldownCoroutine != null)
        {
            StopCoroutine(cooldownCoroutine);
        }
    }
}
