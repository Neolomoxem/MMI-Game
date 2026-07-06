using UnityEngine;
using UnityEditor;

public class WallDumperEditor
{
    [MenuItem("Tools/Dump Walls")]
    public static void Dump()
    {
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            if (go.name.Contains("Wall")) {
                Debug.Log($"[WallDump] {go.name} at {go.transform.position} scale {go.transform.localScale}");
            }
        }
    }
}
