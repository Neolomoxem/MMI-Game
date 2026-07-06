using UnityEngine;
public class WallDumper : MonoBehaviour {
    void Start() {
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            if (go.name.Contains("Wall")) {
                Debug.Log($"[WallDump] {go.name} at {go.transform.position} scale {go.transform.localScale}");
            }
        }
    }
}
