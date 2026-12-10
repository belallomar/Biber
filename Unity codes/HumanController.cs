using UnityEngine;
using UnityEngine.AI;

public class HumanController : MonoBehaviour
{
    public Transform bike;
    public Transform bikeSeatPoint;
    public Animator animator;
    public float mountDistance = 1.5f;

    private NavMeshAgent agent;
    public bool IsWalkingToBike { get; private set; } = false;
    public bool IsMounted { get; private set; } = false;

    private Bike bikeScript;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        bikeScript = bike.GetComponent<Bike>();

        if (animator != null)
        {
            animator.enabled = true; // ensure enabled on start
            if (animator.HasState(0, Animator.StringToHash("Standard Walk")))
            {
                animator.Play("Standard Walk");
            }
        }
    }

    void Update()
    {
        if (IsWalkingToBike && !IsMounted && bike != null)
        {
            float dist = Vector3.Distance(transform.position, bike.position);
            if (dist <= mountDistance)
            {
                MountBike();
            }
            else if (agent.enabled)
            {
                agent.SetDestination(bike.position);
            }
        }
    }

    public void StartWalkingToBike()
    {
        IsWalkingToBike = true;

        if (!agent.enabled) agent.enabled = true;
        agent.SetDestination(bike.position);

        if (animator != null)
        {
            animator.enabled = true; // Re-enable animator before walking
            if (animator.HasState(0, Animator.StringToHash("Standard Walk")))
            {
                animator.Play("Standard Walk");
            }
        }
    }

    void MountBike()
    {
        if (IsMounted) return;

        IsMounted = true;
        IsWalkingToBike = false;

        if (agent.enabled) agent.enabled = false;

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        transform.SetParent(bike);
        transform.position = bikeSeatPoint.position;
        transform.rotation = bikeSeatPoint.rotation;

        if (animator != null && HasParameter(animator, "MountBike", AnimatorControllerParameterType.Trigger))
        {
            animator.SetTrigger("MountBike");
        }

        Debug.Log("🚴 Human mounted bike.");
        bikeScript.NotifyHumanMounted();
    }

    public void Dismount(Vector3 dismountPoint)
    {
        transform.SetParent(null);
        transform.position = dismountPoint;
        transform.rotation = Quaternion.identity;

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = true;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = false;

        if (agent != null) agent.enabled = true;
        IsMounted = false;

        if (animator != null)
        {
            // Optional: play dismount animation first, then disable
            if (animator.HasState(0, Animator.StringToHash("Standard Walk")))
            {
                animator.Play("Standard Walk");
            }

            animator.enabled = false; // 👈 disables animator completely after dismount
        }

        agent.SetDestination(dismountPoint + transform.forward * 3);
    }

    private bool HasParameter(Animator anim, string paramName, AnimatorControllerParameterType type)
    {
        foreach (var param in anim.parameters)
        {
            if (param.name == paramName && param.type == type)
                return true;
        }
        return false;
    }
}
