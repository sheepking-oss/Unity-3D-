using UnityEngine;
using System.Collections.Generic;

public static class CollisionHelper
{
    public static bool CheckContinuousCollision(
        Vector3 previousPosition,
        Vector3 currentPosition,
        float radius,
        LayerMask layerMask,
        out RaycastHit hit)
    {
        hit = new RaycastHit();

        if (previousPosition == currentPosition)
        {
            return false;
        }

        Vector3 direction = currentPosition - previousPosition;
        float distance = direction.magnitude;

        if (distance < Mathf.Epsilon)
        {
            return false;
        }

        direction.Normalize();

        if (Physics.SphereCast(
            previousPosition,
            radius,
            direction,
            out hit,
            distance,
            layerMask,
            QueryTriggerInteraction.Ignore))
        {
            return true;
        }

        if (Physics.Linecast(
            previousPosition,
            currentPosition,
            out hit,
            layerMask,
            QueryTriggerInteraction.Ignore))
        {
            return true;
        }

        return false;
    }

    public static bool CheckFastMovingCollision(
        Vector3 position,
        Vector3 velocity,
        float radius,
        float fixedDeltaTime,
        LayerMask layerMask,
        out RaycastHit hit,
        float distanceMultiplier = 1.5f)
    {
        hit = new RaycastHit();

        float speed = velocity.magnitude;
        if (speed < Mathf.Epsilon)
        {
            return false;
        }

        Vector3 direction = velocity.normalized;
        float raycastDistance = speed * fixedDeltaTime * distanceMultiplier + radius * 2f;

        if (Physics.SphereCast(
            position,
            radius,
            direction,
            out hit,
            raycastDistance,
            layerMask,
            QueryTriggerInteraction.Ignore))
        {
            return true;
        }

        return false;
    }

    public static Collider[] GetOverlappingTargets(
        Vector3 position,
        float radius,
        LayerMask layerMask)
    {
        Collider[] hitColliders = Physics.OverlapSphere(
            position,
            radius,
            layerMask,
            QueryTriggerInteraction.Ignore);

        return hitColliders;
    }

    public static float CalculateCollisionResponseVelocity(
        float incomingVelocity,
        float massRatio,
        float restitution)
    {
        return -incomingVelocity * restitution * (1f - massRatio) / (1f + massRatio);
    }
}

public class CollisionDebugger : MonoBehaviour
{
    [Header("Debug Settings")]
    public bool showCollisionDebug = true;
    public bool showVelocity = true;
    public bool showTrail = true;
    public float trailDuration = 2f;

    [Header("Colors")]
    public Color velocityColor = Color.red;
    public Color collisionColor = Color.green;

    private Rigidbody rb;
    private List<TrailPoint> trailPoints = new List<TrailPoint>();
    private Vector3 lastVelocity;

    private struct TrailPoint
    {
        public Vector3 position;
        public float time;
        public Color color;

        public TrailPoint(Vector3 pos, float t, Color c)
        {
            position = pos;
            time = t;
            color = c;
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (!showCollisionDebug) return;

        if (showTrail && rb != null)
        {
            float currentTime = Time.time;

            trailPoints.RemoveAll(p => currentTime - p.time > trailDuration);

            if (rb.velocity.magnitude > 0.1f)
            {
                trailPoints.Add(new TrailPoint(
                    transform.position,
                    currentTime,
                    Color.Lerp(Color.yellow, Color.red, rb.velocity.magnitude / 20f)
                ));
            }
        }

        if (rb != null)
        {
            lastVelocity = rb.velocity;
        }
    }

    void OnDrawGizmos()
    {
        if (!showCollisionDebug) return;

        if (showVelocity && rb != null && Application.isPlaying)
        {
            Gizmos.color = velocityColor;
            Gizmos.DrawLine(transform.position, transform.position + rb.velocity * 0.5f);

            Vector3 arrowTip = transform.position + rb.velocity * 0.5f;
            Gizmos.DrawSphere(arrowTip, 0.05f);

            if (rb.velocity.magnitude > 0.1f)
            {
                Vector3 perp = Vector3.Cross(rb.velocity, Vector3.up).normalized;
                Gizmos.DrawLine(arrowTip, arrowTip - rb.velocity.normalized * 0.1f + perp * 0.05f);
                Gizmos.DrawLine(arrowTip, arrowTip - rb.velocity.normalized * 0.1f - perp * 0.05f);
            }
        }

        if (showTrail && trailPoints.Count > 1)
        {
            float currentTime = Time.time;
            for (int i = 1; i < trailPoints.Count; i++)
            {
                float alpha = 1f - (currentTime - trailPoints[i].time) / trailDuration;
                if (alpha > 0f)
                {
                    Gizmos.color = new Color(
                        trailPoints[i].color.r,
                        trailPoints[i].color.g,
                        trailPoints[i].color.b,
                        alpha);
                    Gizmos.DrawLine(trailPoints[i - 1].position, trailPoints[i].position);
                }
            }
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (showCollisionDebug)
        {
            Debug.Log($"Collision detected with: {collision.gameObject.name}");
            Debug.Log($"Impact velocity: {lastVelocity.magnitude} m/s");
            Debug.Log($"Contact points: {collision.contacts.Length}");
        }
    }

    public void ClearTrail()
    {
        trailPoints.Clear();
    }
}
