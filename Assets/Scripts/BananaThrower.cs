using UnityEngine;
using System.Collections;

public class BananaThrower : MonoBehaviour
{
    public GameObject bananaPrefab;
    public Transform throwPoint;
    public float maxForce = 20f;
    public float forceMultiplier = 0.1f;
    public TrajectoryPredictor trajectoryPredictor;

    private Vector3 mouseStartPos;
    private Vector3 mouseEndPos;
    private bool isAiming = false;
    private GameObject currentBanana;

    void Start()
    {
        SpawnNewBanana();
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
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
        isAiming = true;
        mouseStartPos = Input.mousePosition;
        
        if (trajectoryPredictor != null)
        {
            trajectoryPredictor.ShowTrajectory();
        }
    }

    void UpdateAim()
    {
        mouseEndPos = Input.mousePosition;
        Vector3 force = CalculateForce();
        
        if (trajectoryPredictor != null)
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
        
        if (currentBanana != null)
        {
            Rigidbody rb = currentBanana.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.AddForce(force, ForceMode.Impulse);
            }
        }
        
        if (trajectoryPredictor != null)
        {
            trajectoryPredictor.HideTrajectory();
        }
        
        StartCoroutine(SpawnBananaAfterDelay(1f));
    }

    IEnumerator SpawnBananaAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        SpawnNewBanana();
    }

    void SpawnNewBanana()
    {
        if (bananaPrefab != null && throwPoint != null)
        {
            currentBanana = Instantiate(bananaPrefab, throwPoint.position, throwPoint.rotation);
            Rigidbody rb = currentBanana.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
            }
        }
    }
}
