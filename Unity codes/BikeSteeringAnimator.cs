using UnityEngine;
using UnityEngine.AI;

public class BikeSteeringAnimator : MonoBehaviour
{
    [SerializeField] private Transform frontCycle;
    [SerializeField] private NavMeshAgent agent;

    // Animation parameters
    private Vector3 leftPos = new Vector3(-11f, 0f, 3.5f);
    private Vector3 rightPos = new Vector3(11f, 0f, 3.5f);
    private Vector3 centerPos = new Vector3(0f, 0f, 0f);

    private Quaternion leftRot = Quaternion.Euler(0f, 30f, 0f);
    private Quaternion rightRot = Quaternion.Euler(0f, -30f, 0f);
    private Quaternion centerRot = Quaternion.Euler(0f, 0f, 0f);

    private void Update()
    {
        Vector3 localVelocity = transform.InverseTransformDirection(agent.velocity);

        // Threshold to detect turning
        float x = localVelocity.x;

        if (x > 0.1f)
        {
            // Turning Left
            AnimateSteering(leftPos, leftRot);
        }
        else if (x < -0.1f)
        {
            // Turning Right
            AnimateSteering(rightPos, rightRot);
        }
        else
        {
            // Going Straight
            AnimateSteering(centerPos, centerRot);
        }
    }

    private void AnimateSteering(Vector3 targetLocalPos, Quaternion targetRotation)
    {
        // Smooth interpolation
        frontCycle.localPosition = Vector3.Lerp(frontCycle.localPosition, targetLocalPos, Time.deltaTime * 5f);
        frontCycle.localRotation = Quaternion.Slerp(frontCycle.localRotation, targetRotation, Time.deltaTime * 5f);
    }
}
