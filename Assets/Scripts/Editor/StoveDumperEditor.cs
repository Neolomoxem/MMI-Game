using UnityEngine;
using UnityEditor;

public class StoveDumperEditor
{
    [MenuItem("Tools/Dump Stove")]
    public static void Dump()
    {
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            if (go.name.Contains("Stove") || go.name.Contains("Counter")) {
                Debug.Log($"[StoveDump] {go.name} at {go.transform.position}");
            }
        }
    }
}
