using UnityEngine;
using UnityEngine.AI;

public class CarPatroller : MonoBehaviour
{
    public Transform[] patrolPoints;
    private NavMeshAgent agent;
    private int currentPoint = 0;
    private bool isPaused = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (patrolPoints.Length > 0)
            agent.SetDestination(patrolPoints[currentPoint].position);
    }

    void Update()
    {
        if (isPaused || patrolPoints.Length == 0)
            return;

        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            currentPoint = (currentPoint + 1) % patrolPoints.Length;
            agent.SetDestination(patrolPoints[currentPoint].position);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Bike")) // Make sure your bike has the "Bike" tag
        {
            Debug.Log("🚧 car just triggered by bike " + other);
            agent.isStopped = true;
            isPaused = true;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Bike"))
        {
            agent.isStopped = false;
            isPaused = false;
        }
    }
}
