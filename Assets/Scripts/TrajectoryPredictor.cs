using UnityEngine;
using System.Collections.Generic;

public class TrajectoryPredictor : MonoBehaviour
{
    [Header("Trajectory Settings")]
    public LineRenderer lineRenderer;
    public int maxPoints = 50;
    public float timeStep = 0.15f;
    public float gravity = 9.8f;
    public LayerMask collisionLayerMask;

    [Header("Optimization")]
    public bool useFixedUpdate = true;
    public int predictionSkipFrames = 0;

    private bool isShowingTrajectory = false;
    private Vector3[] trajectoryPoints;
    private int currentPointCount = 0;
    private int frameCounter = 0;
    private Vector3 lastStartPosition;
    private Vector3 lastForce;

    void Awake()
    {
        trajectoryPoints = new Vector3[maxPoints];
    }

    void Start()
    {
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
        }

        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 0;
            lineRenderer.enabled = false;
        }
    }

    public void PredictTrajectory(Vector3 startPosition, Vector3 force)
    {
        if (lineRenderer == null) return;
        if (!isShowingTrajectory) return;

        if (predictionSkipFrames > 0)
        {
            frameCounter++;
            if (frameCounter < predictionSkipFrames) return;
            frameCounter = 0;
        }

        if (force == Vector3.zero)
        {
            ClearTrajectory();
            return;
        }

        CalculateTrajectory(startPosition, force);
        UpdateLineRenderer();
    }

    void CalculateTrajectory(Vector3 startPosition, Vector3 force)
    {
        currentPointCount = 0;
        Vector3 currentPosition = startPosition;
        Vector3 currentVelocity = force;

        trajectoryPoints[currentPointCount] = currentPosition;
        currentPointCount++;

        for (int i = 1; i < maxPoints; i++)
        {
            Vector3 nextPosition = currentPosition + currentVelocity * timeStep;
            Vector3 nextVelocity = currentVelocity + Vector3.down * gravity * timeStep;

            if (Physics.Linecast(currentPosition, nextPosition, collisionLayerMask))
            {
                break;
            }

            currentPosition = nextPosition;
            currentVelocity = nextVelocity;
            trajectoryPoints[currentPointCount] = currentPosition;
            currentPointCount++;
        }
    }

    void UpdateLineRenderer()
    {
        if (lineRenderer == null) return;

        lineRenderer.positionCount = currentPointCount;

        if (currentPointCount > 0)
        {
            lineRenderer.SetPositions(trajectoryPoints);
        }
    }

    public void ClearTrajectory()
    {
        currentPointCount = 0;
        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 0;
        }
    }

    public void ShowTrajectory()
    {
        isShowingTrajectory = true;
        if (lineRenderer != null)
        {
            lineRenderer.enabled = true;
        }
    }

    public void HideTrajectory()
    {
        isShowingTrajectory = false;
        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
        }
        ClearTrajectory();
    }

    void OnDestroy()
    {
        trajectoryPoints = null;
    }

    public int GetCurrentPointCount()
    {
        return currentPointCount;
    }

    public bool IsShowingTrajectory()
    {
        return isShowingTrajectory;
    }
}
