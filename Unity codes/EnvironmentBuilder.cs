using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class EnvironmentBuilder : MonoBehaviour
{
    public TextAsset mapTextFile;
    public GameObject roadPrefab;
    public GameObject buildingPrefab;
    public GameObject pavementPrefab;

    public GameObject treePrefab;
    public GameObject benchPrefab;
    public GameObject lampPrefab;

    public List<Material> buildingMaterials; // Assign 10 materials in the Inspector
    public float tileSize = 1f;

    private int pavementDecorationCounter = 0;

    public void BuildEnvironment()
    {
        if (mapTextFile == null)
        {
            Debug.LogError("Map text file is not assigned.");
            return;
        }

        if (buildingMaterials == null || buildingMaterials.Count < 10)
        {
            Debug.LogError("Please assign 10 building materials in the Inspector.");
            return;
        }

        CreateOrClearGroup("Road");
        CreateOrClearGroup("Building");
        CreateOrClearGroup("Pavement");
        CreateOrClearGroup("Tree");
        CreateOrClearGroup("Bench");
        CreateOrClearGroup("Lamp");

        Transform roadParent = transform.Find("Road");
        Transform buildingParent = transform.Find("Building");
        Transform pavementParent = transform.Find("Pavement");
        Transform treeParent = transform.Find("Tree");
        Transform benchParent = transform.Find("Bench");
        Transform lampParent = transform.Find("Lamp");

        string[] lines = mapTextFile.text.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
        int rows = lines.Length;
        int cols = lines[0].Split(' ').Length;

        // Create one big road base (ground)
        GameObject roadBase = PrefabUtility.InstantiatePrefab(roadPrefab) as GameObject;
        roadBase.transform.localScale = new Vector3(cols * tileSize, 1, rows * tileSize);
        roadBase.transform.position = new Vector3((cols - 1) * tileSize / 2f, 0, -(rows - 1) * tileSize / 2f);
        roadBase.transform.SetParent(roadParent);

        for (int y = 0; y < rows; y++)
        {
            string[] cells = lines[y].Split(' ');
            for (int x = 0; x < cols; x++)
            {
                if (!int.TryParse(cells[x], out int type)) continue;

                Vector3 position = new Vector3(x * tileSize, 0.01f, -y * tileSize);

                switch (type)
                {
                    case 1: // Building
                        GameObject building = PrefabUtility.InstantiatePrefab(buildingPrefab) as GameObject;
                        if (building != null)
                        {
                            int height = Random.Range(1, 11); // 1 to 10
                            building.transform.position = position + Vector3.up * (height / 2f);
                            building.transform.localScale = new Vector3(1, height, 1);
                            building.transform.SetParent(buildingParent);

                            Renderer renderer = building.GetComponentInChildren<Renderer>();
                            if (renderer != null && height - 1 < buildingMaterials.Count)
                            {
                                renderer.material = buildingMaterials[height - 1];
                            }
                        }
                        break;

                    case 2: // Pavement
                        GameObject pavement = PrefabUtility.InstantiatePrefab(pavementPrefab) as GameObject;
                        if (pavement != null)
                        {
                            pavement.transform.position = position;
                            pavement.transform.SetParent(pavementParent);

                            AddPavementDecoration(position, treeParent, benchParent, lampParent);
                        }
                        break;
                }
            }
        }

        Debug.Log("Environment built successfully.");
    }

    private void AddPavementDecoration(Vector3 position, Transform treeParent, Transform benchParent, Transform lampParent)
    {
        // Place one decoration every 10 pavement tiles
        if (pavementDecorationCounter % 10 == 0)
        {
            int decorType = (pavementDecorationCounter / 10) % 3; // 0 = tree, 1 = bench, 2 = lamp
            GameObject decorPrefab = null;
            Transform decorParent = null;

            switch (decorType)
            {
                case 0:
                    decorPrefab = treePrefab;
                    decorParent = treeParent;
                    break;
                case 1:
                    decorPrefab = benchPrefab;
                    decorParent = benchParent;
                    break;
                case 2:
                    decorPrefab = lampPrefab;
                    decorParent = lampParent;
                    break;
            }

            if (decorPrefab != null && decorParent != null)
            {
                GameObject decor = PrefabUtility.InstantiatePrefab(decorPrefab) as GameObject;
                if (decor != null)
                {
                    decor.transform.position = position + Vector3.up * 0.5f;
                    decor.transform.SetParent(decorParent);
                }
            }
        }

        pavementDecorationCounter++;
    }

    private void CreateOrClearGroup(string groupName)
    {
        Transform existing = transform.Find(groupName);
        if (existing != null)
        {
            while (existing.childCount > 0)
            {
                DestroyImmediate(existing.GetChild(0).gameObject);
            }
        }
        else
        {
            GameObject newGroup = new GameObject(groupName);
            newGroup.transform.SetParent(transform);
        }
    }
}
