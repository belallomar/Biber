using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MiniMapTracker : MonoBehaviour
{
    [Header("References")]
    public Transform bike;
    public RectTransform icon;
    public RawImage miniMapImage;

    [Header("Map Dimensions (in world units)")]
    public float mapWidth = 247f;
    public float mapHeight = 196f;

    [Header("Path Visualization")]
    public List<Vector3> pathPoints = new List<Vector3>();
    public RectTransform pathContainer;   // UI container (under minimap) for lines
    public GameObject linePrefab;         // Line prefab: a thin UI Image with pivot at (0, 0.5)

    private List<GameObject> currentLines = new List<GameObject>();

    void Update()
    {
        if (bike == null || icon == null || miniMapImage == null)
            return;

        RectTransform mapRect = miniMapImage.rectTransform;

        float normalizedX = Mathf.Clamp01(bike.position.x / mapWidth);
        float normalizedY = Mathf.Clamp01((bike.position.z + mapHeight) / mapHeight);

        float pixelX = normalizedX * mapRect.rect.width;
        float pixelY = normalizedY * mapRect.rect.height;

        icon.anchoredPosition = new Vector2(pixelX, pixelY);

        DrawPathOnMiniMap();
    }

    void DrawPathOnMiniMap()
    {
        // Clear previous lines
        foreach (var line in currentLines)
            Destroy(line);
        currentLines.Clear();

        if (pathPoints.Count < 2 || pathContainer == null || linePrefab == null)
            return;

        RectTransform mapRect = miniMapImage.rectTransform;

        for (int i = 0; i < pathPoints.Count - 1; i++)
        {
            Vector2 start = WorldToMap(pathPoints[i], mapRect);
            Vector2 end = WorldToMap(pathPoints[i + 1], mapRect);

            Vector2 direction = end - start;
            float distance = direction.magnitude;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            GameObject line = Instantiate(linePrefab, pathContainer);
            RectTransform lineRect = line.GetComponent<RectTransform>();

            // Place at start, point toward end
            lineRect.anchoredPosition = start;
            lineRect.sizeDelta = new Vector2(distance, 2f); // width = length of line, height = thickness
            lineRect.localRotation = Quaternion.Euler(0f, 0f, angle); // rotate to match direction

            currentLines.Add(line);
        }
    }


    Vector2 WorldToMap(Vector3 worldPos, RectTransform mapRect)
    {
        float x = Mathf.Clamp01(worldPos.x / mapWidth) * mapRect.rect.width;
        float y = Mathf.Clamp01((worldPos.z + mapHeight) / mapHeight) * mapRect.rect.height;
        return new Vector2(x, y);
    }
}
