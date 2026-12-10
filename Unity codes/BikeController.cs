using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[RequireComponent(typeof(NavMeshAgent))]
public class BikeController : MonoBehaviour
{
    [Header("Battery Settings")]
    public float maxBattery = 10f;
    public float currentBattery;
    public float consumptionPerUnit = 1f;

    [Header("Stations")]
    public Station[] allStations;

    [Header("Events")]
    public UnityEvent OnBatteryDepleted;

    private Vector3 lastPosition;
    private NavMeshAgent agent;
    private bool isBatteryDead = false;

    private Vector3 lastTarget;
    private bool hasTarget = false;

    public bool isHumanMounted { get; private set; } = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        currentBattery = maxBattery;
        lastPosition = transform.position;

        if (OnBatteryDepleted == null)
            OnBatteryDepleted = new UnityEvent();
    }

    void Update()
    {
        UpdateBattery();
        CheckArrival();
    }

    void UpdateBattery()
    {
        float distanceMoved = Vector3.Distance(transform.position, lastPosition);
        currentBattery -= distanceMoved * consumptionPerUnit;
        currentBattery = Mathf.Clamp(currentBattery, 0f, maxBattery);
        lastPosition = transform.position;

        if (currentBattery <= 0f && !isBatteryDead)
        {
            HandleBatteryDepletion();
        }
    }

    void CheckArrival()
    {
        if (agent.enabled && agent.isOnNavMesh && agent.remainingDistance <= agent.stoppingDistance && !agent.pathPending)
        {
            if (hasTarget)
            {
                hasTarget = false;
                Debug.Log("✅ Reached destination. Human can dismount now.");
                OnArrivedAtDestination();
            }
        }
    }

    void HandleBatteryDepletion()
    {
        isBatteryDead = true;
        StopMoving();
        Debug.Log("🔋 Battery depleted. Bike stopped.");
        OnBatteryDepleted.Invoke();
    }

    public void StopMoving()
    {
        if (agent != null && agent.enabled)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    public void ResumeMoving()
    {
        if (agent != null && agent.enabled)
        {
            agent.isStopped = false;
        }
    }

    public void SetDestination(Vector3 target)
    {
        if (HasBatteryToReach(target))
        {
            ResumeMoving();
            agent.SetDestination(target);
            lastTarget = target;
            hasTarget = true;
        }
        else
        {
            Debug.LogWarning("Not enough battery to reach the target.");
        }
    }

    public bool HasBatteryToReach(Vector3 target)
    {
        float distance = Vector3.Distance(transform.position, target);
        float required = distance * consumptionPerUnit;
        return currentBattery >= required;
    }

    public (Station bestStation, float estimatedBatteryUsage, float reward) DecideBestStation()
    {
        Station bestStation = null;
        float bestReward = float.NegativeInfinity;
        float bestUsage = 0f;

        foreach (var st in allStations)
        {
            float dist = Vector3.Distance(transform.position, st.transform.position);
            float usage = dist * consumptionPerUnit;
            float remaining = currentBattery - usage;

            if (remaining <= 0f) continue;

            float reward = 0.4f * st.demand + 0.6f * (1f - usage / maxBattery);
            if (reward > bestReward)
            {
                bestReward = reward;
                bestStation = st;
                bestUsage = usage;
            }
        }

        return (bestStation, bestUsage, bestReward);
    }

    public void NotifyHumanMounted()
    {
        isHumanMounted = true;
        Debug.Log("✅ Human is now mounted. Bike will start moving.");
    }

    public void NotifyHumanDismounted()
    {
        isHumanMounted = false;
        Debug.Log("👋 Human dismounted. AI can take over again.");
    }

    private void OnArrivedAtDestination()
    {
        if (isHumanMounted)
        {
            // Trigger dismount externally from HumanController
        }
    }

    void OnGUI()
    {
        GUI.Label(new Rect(10, 10, 200, 20), $"Battery: {currentBattery:F2}");
        for (int i = 0; i < allStations.Length; i++)
        {
            GUI.Label(new Rect(10, 30 + i * 20, 200, 20),
                      $"{allStations[i].name} Demand: {allStations[i].demand:F2}");
        }
    }
}
