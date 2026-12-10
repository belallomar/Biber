using UnityEngine;

public class MapGenerator : MonoBehaviour
{
    public TextAsset mapFile;
    public GameObject roadPrefab;
    public GameObject buildingPrefab;
    public GameObject pavementPrefab;

    public float spacing = 1.0f;

    // Optional: Editable height range in Inspector
    public float minBuildingHeight = 0.1f;
    public float maxBuildingHeight = 5f;

    void Start()
    {
        string[] lines = mapFile.text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;

            string[] values = lines[i].Trim().Split(' ');
            for (int j = 0; j < values.Length; j++)
            {
                int val;
                if (!int.TryParse(values[j], out val)) continue;

                GameObject prefabToUse = null;
                float height = 0.1f;

                if (val == 0)
                {
                    prefabToUse = roadPrefab;
                    height = 0.1f;
                }
                else if (val == 1)
                {
                    prefabToUse = buildingPrefab;
                    height = Random.Range(minBuildingHeight, maxBuildingHeight);
                }
                else if (val == 2)
                {
                    prefabToUse = pavementPrefab;
                    height = 0.19f;
                }

                if (prefabToUse != null)
                {
                    Vector3 position = new Vector3(j * spacing, height / 2f, -i * spacing);
                    GameObject obj = Instantiate(prefabToUse, position, Quaternion.identity);
                    obj.transform.localScale = new Vector3(1, height, 1);
                }
            }
        }
        int mapHeight = lines.Length;
        int mapWidth = lines[0].Trim().Split(' ').Length;

        float worldWidth = mapWidth * spacing;
        float worldHeight = mapHeight * spacing;

        Debug.Log("🗺 Map Size in Blocks: " + mapWidth + "x" + mapHeight);
        Debug.Log("📏 Map Size in Unity Units: " + worldWidth + "x" + worldHeight);

    }

}
