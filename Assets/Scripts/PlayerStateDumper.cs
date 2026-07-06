using UnityEngine;
public class PlayerStateDumper : MonoBehaviour {
    void Start() {
        var fpc = FindAnyObjectByType<StarterAssets.FirstPersonController>();
        if (fpc != null) {
            Debug.Log($"[PlayerState] FirstPersonController enabled: {fpc.enabled}");
        }
    }
}
