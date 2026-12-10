using UnityEngine;
using System.Collections;

public class BikeBrain : MonoBehaviour
{
    private BikeController bikeController;
    private Bike bike;

    void Start()
    {
        bikeController = GetComponent<BikeController>();
        bike = GetComponent<Bike>();

        if (bikeController == null || bike == null)
        {
            Debug.LogError("BikeController or Bike script not found on the GameObject!");
            return;
        }

        StartCoroutine(AutoDecisionLoop());
    }

    void ChooseNewStation()
    {
        var decision = bikeController.DecideBestStation();
        if (decision.bestStation != null)
        {
            bikeController.SetDestination(decision.bestStation.transform.position);
            Debug.Log($"🚴 Heading to {decision.bestStation.name} with reward {decision.reward:F2}");
        }
        else
        {
            Debug.Log("⚠️ No reachable stations found.");
        }
    }

    IEnumerator AutoDecisionLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(5f);

            // Skip AI decision-making if a human is riding
            if (bike.ishumanMounted)
            {
                Debug.Log("🤖 Skipping AI decision: Human is on the bike.");
                continue;
            }

            ChooseNewStation();
        }
    }
}
