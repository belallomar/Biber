using UnityEngine;

public class BikeVisionSystem : MonoBehaviour
{
    public Camera visionCamera;
    public float detectionDistance = 5f;
    public LayerMask obstacleLayer; // Only cars or tagged layers

    private BikeController bikeController;

    void Start()
    {
        bikeController = GetComponentInParent<BikeController>();
        if (visionCamera == null)
        {
            Debug.LogError("Vision camera not assigned.");
        }
    }

    void Update()
    {
        if (DetectObstacle())
        {
            bikeController.StopMoving();  // This method will be implemented in BikeController
        }
    }

    bool DetectObstacle()
    {
        Ray ray = new Ray(visionCamera.transform.position, visionCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, detectionDistance, obstacleLayer))
        {
            if (hit.collider.CompareTag("Car"))
            {
                Debug.Log("Car detected!");
                return true;
            }
        }
        return false;
    }
}
