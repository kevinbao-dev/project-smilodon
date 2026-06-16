#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

public static class GrassMeshGenerator
{
    [MenuItem("Tools/Project Smilodon/Generate Optimized Grass Mesh")]
    public static void GenerateAndSaveMesh()
    {
        // Call the generation logic from your existing script
        Mesh generatedMesh = GrassCrossMeshGenerator.Create();

        // Ensure the directory exists
        string folder = "Assets/Generated";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets", "Generated");
        }

        string path = $"{folder}/OptimizedGrassMesh.asset";

        // Save the mesh to the hard drive
        AssetDatabase.CreateAsset(generatedMesh, path);
        AssetDatabase.SaveAssets();

        Debug.Log($"Generated optimized grass mesh at {path}");
        
        // Highlight the new file in the project window
        EditorGUIUtility.PingObject(generatedMesh);
    }
}
#endif