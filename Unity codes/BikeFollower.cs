using UnityEngine;

public class BikeFollower : MonoBehaviour
{
    public Transform target;
    public float moveSpeed = 5f;
    public float rotateSpeed = 720f;
    public float obstacleCheckDistance = 1f; // How far ahead to check for obstacles
    public LayerMask obstacleLayer; // Assign buildings/pavements layer here

    private void Update()
    {
        if (target == null) return;

        Vector3 targetPosition = new Vector3(target.position.x, transform.position.y, target.position.z);
        Vector3 direction = (targetPosition - transform.position).normalized;

        if (direction.magnitude > 0.01f)
        {
            // Rotate smoothly towards target
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, lookRotation, rotateSpeed * Time.deltaTime);

            // Check for obstacles
            if (!IsObstacleAhead())
            {
                transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
            }
            else
            {
                // 🚫 Stop movement if obstacle detected
                Debug.Log("🚧 Obstacle detected! Bike stopped.");
            }
        }
    }

    private bool IsObstacleAhead()
    {
        Vector3 origin = transform.position + Vector3.up * 0.5f; // Start ray a little above ground
        Vector3 direction = transform.forward;

        // Cast a ray forward
        return Physics.Raycast(origin, direction, obstacleCheckDistance, obstacleLayer);
    }
}
