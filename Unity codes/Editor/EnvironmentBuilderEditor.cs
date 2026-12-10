using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(EnvironmentBuilder))]
public class EnvironmentBuilderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EnvironmentBuilder builder = (EnvironmentBuilder)target;

        if (GUILayout.Button("Build Environment"))
        {
            builder.BuildEnvironment();
        }
    }
}
