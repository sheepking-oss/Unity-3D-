using UnityEngine;
using System.Collections.Generic;

public class TrajectoryPredictor : MonoBehaviour
{
    public LineRenderer lineRenderer;
    public int maxPoints = 100;
    public float timeStep = 0.1f;
    public float gravity = 9.8f;
    public LayerMask collisionLayerMask;

    private bool isShowingTrajectory = false;
    private List<Vector3> trajectoryPoints = new List<Vector3>();

    void Start()
    {
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
        }
        
        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 0;
        }
    }

    public void PredictTrajectory(Vector3 startPosition, Vector3 force)
    {
        if (lineRenderer == null) return;

        trajectoryPoints.Clear();
        Vector3 currentPosition = startPosition;
        Vector3 currentVelocity = force;

        trajectoryPoints.Add(currentPosition);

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
            trajectoryPoints.Add(currentPosition);
        }

        UpdateLineRenderer();
    }

    void UpdateLineRenderer()
    {
        if (lineRenderer != null)
        {
            lineRenderer.positionCount = trajectoryPoints.Count;
            lineRenderer.SetPositions(trajectoryPoints.ToArray());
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
    }
}
