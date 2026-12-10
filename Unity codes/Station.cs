using UnityEngine;

public class Station : MonoBehaviour
{
    [Range(0f, 5f)]
    public float demand =1f;

    void Update()
    {
        // Optional: slowly change demand over time
        demand += Random.Range(-3f, 3f);
        demand = Mathf.Clamp01(demand);
    }
}
