using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class Bike : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float obstacleCheckDistance = 5.0f;
    [SerializeField] LayerMask obstacleMask;
    [SerializeField] float rerouteOffset = 2.0f;
    [SerializeField] MiniMapTracker miniMapTracker;
    [SerializeField] Transform human;
    [SerializeField] float stopDistanceFromHuman = 3.0f;
    [SerializeField] Transform bikeSeatPoint;
    [SerializeField] Transform finalTarget;

    private bool waitingForHuman = true;
    public bool ishumanMounted { get; private set; } = false;
    private NavMeshAgent agent;
    private Vector3 lastTargetPosition;
    private bool isRerouting = false;

    private int frameCounter = 0;
    private float dismountThreshold = 1.0f;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    void Start()
    {
        SetInitialDestinationNearHuman();
        UpdateMiniMapPath();
    }

    void Update()
    {
        if (waitingForHuman)
        {
            frameCounter++;
            if (frameCounter >= 120)
            {
                frameCounter = 0;
                SetInitialDestinationNearHuman();
            }

            float distanceToTarget = Vector3.Distance(transform.position, agent.destination);
            if (distanceToTarget < 0.5f && agent.remainingDistance < 0.5f && !agent.pathPending)
            {
                agent.isStopped = true;
                agent.enabled = false;
                waitingForHuman = false;

                human.GetComponent<HumanController>().StartWalkingToBike();
            }
        }

        if (ishumanMounted)
        {
            if (IsObstacleAhead())
            {
                if (!agent.isStopped && !isRerouting)
                {
                    Vector3 carPos = GetObstaclePosition();
                    RerouteAround(carPos);
                    isRerouting = true;
                }
            }
            else
            {
                if (agent.isStopped)
                    agent.isStopped = false;

                // Continuously re-attempt to reach the final target after a reroute
                if (isRerouting)
                {
                    Vector3 directionToTarget = (finalTarget.position - transform.position).normalized;
                    Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;

                    if (!Physics.Raycast(rayOrigin, directionToTarget, obstacleCheckDistance, obstacleMask))
                    {
                        Debug.Log("✅ Path is now clear, returning to final target.");
                        agent.SetDestination(finalTarget.position);
                        isRerouting = false;
                        UpdateMiniMapPath();
                    }
                    else
                    {
                        Vector3 carPos = GetObstaclePosition();
                        RerouteAround(carPos);
                    }
                }

                if (finalTarget.position != lastTargetPosition)
                {
                    lastTargetPosition = finalTarget.position;
                    agent.SetDestination(finalTarget.position);
                    UpdateMiniMapPath();
                }

                if (!agent.pathPending && agent.remainingDistance < 1f &&
                    Vector3.Distance(transform.position, finalTarget.position) < dismountThreshold)
                {
                    DismountHuman();
                }
            }
        }
    }

    void SetInitialDestinationNearHuman()
    {
        if (!agent.enabled) return;

        Vector3 destination = human.position - (human.forward * stopDistanceFromHuman);
        agent.SetDestination(destination);
        UpdateMiniMapPath();
    }

    public void NotifyHumanMounted()
    {
        ishumanMounted = true;

        if (!agent.enabled) agent.enabled = true;
        agent.isStopped = false;

        Debug.Log("✅ Human is now mounted. Bike will start moving.");
        StartBikeToTarget();
    }

    public void StartBikeToTarget()
    {
        lastTargetPosition = finalTarget.position;
        agent.SetDestination(finalTarget.position);
        UpdateMiniMapPath();
    }

    void DismountHuman()
    {
        human.SetParent(null);
        human.position = transform.position + transform.right * 2;
        human.GetComponent<HumanController>().enabled = true;

        ishumanMounted = false;
        Debug.Log("👋 Human dismounted at target");
    }

    bool IsObstacleAhead()
    {
        Vector3 direction = agent.velocity.normalized;
        if (direction == Vector3.zero) direction = transform.forward;

        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
        if (Physics.Raycast(rayOrigin, direction, out RaycastHit hit, obstacleCheckDistance, obstacleMask))
        {
            Debug.DrawRay(rayOrigin, direction * hit.distance, Color.red);
            return true;
        }
        Debug.DrawRay(rayOrigin, direction * obstacleCheckDistance, Color.green);
        return false;
    }

    Vector3 GetObstaclePosition()
    {
        Vector3 direction = agent.velocity.normalized;
        if (direction == Vector3.zero) direction = transform.forward;

        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
        if (Physics.Raycast(rayOrigin, direction, out RaycastHit hit, obstacleCheckDistance, obstacleMask))
        {
            return hit.point;
        }
        return Vector3.zero;
    }

    void RerouteAround(Vector3 obstaclePos)
    {
        Vector3 bikePos = transform.position;
        Vector3 toTarget = (target.position - bikePos).normalized;

        Vector3 detourDir = Vector3.Cross(toTarget, Vector3.up).normalized;
        Vector3 leftDetour = bikePos + detourDir * rerouteOffset;
        Vector3 rightDetour = bikePos - detourDir * rerouteOffset;

        Vector3 chosen = (Vector3.Distance(leftDetour, target.position) < Vector3.Distance(rightDetour, target.position))
            ? leftDetour : rightDetour;

        Debug.Log("🚧 Rerouting around obstacle to: " + chosen);
        agent.SetDestination(chosen);
        UpdateMiniMapPath();
    }

    void UpdateMiniMapPath()
    {
        if (miniMapTracker != null && agent.hasPath)
        {
            miniMapTracker.pathPoints = new List<Vector3>(agent.path.corners);
        }
    }
}
