using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Attached to PlayerCapsule at runtime to diagnose input/movement issues.
/// Also wires the Cinemachine VC Follow target if not already set.
/// </summary>
public class PlayerDiagnostics : MonoBehaviour
{
    void Start()
    {
        // Check input system
        var playerInput = GetComponent<PlayerInput>();
        if (playerInput == null)
            Debug.LogError("[PlayerDiag] No PlayerInput component found!");
        else if (playerInput.actions == null)
            Debug.LogError("[PlayerDiag] PlayerInput has no actions asset assigned!");
        else
            Debug.Log($"[PlayerDiag] PlayerInput OK. Current control scheme: {playerInput.currentControlScheme}, Default map: {playerInput.defaultActionMap}");

        // Check StarterAssetsInputs
        var inputs = GetComponent<StarterAssets.StarterAssetsInputs>();
        if (inputs == null)
            Debug.LogError("[PlayerDiag] No StarterAssetsInputs found!");
        else
            Debug.Log("[PlayerDiag] StarterAssetsInputs OK. cursorLocked=" + inputs.cursorLocked + " cursorInputForLook=" + inputs.cursorInputForLook);

        // Check FirstPersonController
        var fps = GetComponent<StarterAssets.FirstPersonController>();
        if (fps == null)
            Debug.LogError("[PlayerDiag] No FirstPersonController found!");
        else
            Debug.Log($"[PlayerDiag] FirstPersonController OK. Grounded={fps.Grounded}, GroundLayers={fps.GroundLayers.value}");

        // Check Cinemachine VC wiring - find by component type name to avoid namespace issues
        var allMono = FindObjectsByType<MonoBehaviour>();
        Component vcam = null;
        foreach (var mb in allMono)
        {
            if (mb.GetType().Name == "CinemachineVirtualCamera")
            {
                vcam = mb;
                break;
            }
        }

        if (vcam == null)
            Debug.LogError("[PlayerDiag] No CinemachineVirtualCamera found in scene!");
        else
        {
            // Use reflection to check Follow
            var followProp = vcam.GetType().GetProperty("Follow");
            if (followProp != null)
            {
                var currentFollow = followProp.GetValue(vcam) as Transform;
                if (currentFollow == null)
                {
                    var cameraTarget = transform.Find("PlayerCameraRoot");
                    if (cameraTarget != null)
                    {
                        followProp.SetValue(vcam, cameraTarget);
                        Debug.Log("[PlayerDiag] Auto-wired Cinemachine VC Follow to PlayerCameraRoot.");
                    }
                    else
                        Debug.LogError("[PlayerDiag] PlayerCameraRoot not found under PlayerCapsule!");
                }
                else
                    Debug.Log($"[PlayerDiag] Cinemachine VC Follow already set to: {currentFollow.name}");
            }
        }

        // Check MainCamera
        var mainCam = Camera.main;
        if (mainCam == null)
            Debug.LogError("[PlayerDiag] No main camera found!");
        else
            Debug.Log($"[PlayerDiag] MainCamera OK: {mainCam.name}, enabled={mainCam.enabled}, depth={mainCam.depth}");
    }

    void Update()
    {
        if (Time.frameCount % 120 == 0)
        {
            var inputs = GetComponent<StarterAssets.StarterAssetsInputs>();
            if (inputs != null && inputs.move != Vector2.zero)
                Debug.Log($"[PlayerDiag] Move input detected: {inputs.move}");
        }
    }
}
