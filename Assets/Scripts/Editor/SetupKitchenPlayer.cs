using UnityEditor;
using UnityEngine;

public static class SetupKitchenPlayer
{
    [MenuItem("Tools/Setup Kitchen Player")]
    static void Run()
    {
        // 1. Clean up any previous setup / default objects
        foreach (var name in new[] { "Main Camera", "MainCamera", "PlayerCapsule", "PlayerFollowCamera", "TestCarriable_Ingredient" })
        {
            var obj = GameObject.Find(name);
            if (obj != null)
            {
                Object.DestroyImmediate(obj);
                Debug.Log($"Removed existing '{name}'.");
            }
        }

        // 2. Find the kitchen floor to determine spawn height
        var floor = GameObject.Find("Floor");
        float spawnY = 1.0f;
        if (floor != null)
        {
            spawnY = floor.transform.position.y + 1.0f;
        }

        // 3. Instantiate PlayerCapsule (body + controller)
        var capsulePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/StarterAssets/FirstPersonController/Prefabs/PlayerCapsule.prefab");
        if (capsulePrefab == null)
        {
            Debug.LogError("Could not find PlayerCapsule.prefab!");
            return;
        }
        var player = (GameObject)PrefabUtility.InstantiatePrefab(capsulePrefab);
        player.transform.position = new Vector3(0f, spawnY, 0f);
        player.name = "PlayerCapsule";
        Undo.RegisterCreatedObjectUndo(player, "Place Kitchen Player");
        Debug.Log("PlayerCapsule placed.");

        // 4. Instantiate MainCamera (Camera + AudioListener + CinemachineBrain)
        var mainCamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/StarterAssets/FirstPersonController/Prefabs/MainCamera.prefab");
        if (mainCamPrefab != null)
        {
            var mainCam = (GameObject)PrefabUtility.InstantiatePrefab(mainCamPrefab);
            mainCam.transform.position = new Vector3(0f, spawnY + 0.375f, 0f);
            mainCam.name = "MainCamera";
            Undo.RegisterCreatedObjectUndo(mainCam, "Place Kitchen Player");
            Debug.Log("MainCamera placed.");
        }
        else
        {
            Debug.LogError("Could not find MainCamera.prefab!");
        }

        // 5. Instantiate PlayerFollowCamera (Cinemachine Virtual Camera)
        var followCamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/StarterAssets/FirstPersonController/Prefabs/PlayerFollowCamera.prefab");
        if (followCamPrefab != null)
        {
            var followCam = (GameObject)PrefabUtility.InstantiatePrefab(followCamPrefab);
            followCam.transform.position = new Vector3(0f, spawnY + 0.375f, 0f);
            followCam.name = "PlayerFollowCamera";
            Undo.RegisterCreatedObjectUndo(followCam, "Place Kitchen Player");
            Debug.Log("PlayerFollowCamera placed.");
        }
        else
        {
            Debug.LogError("Could not find PlayerFollowCamera.prefab!");
        }

        // 6. Add diagnostics + configure
        player.AddComponent<PlayerDiagnostics>();
        var playerCarry = player.AddComponent<PlayerCarry>();

        // Add focus + commander for sous chef interaction
        var playerFocus = player.GetComponent<PlayerFocus>();
        if (playerFocus == null)
            player.AddComponent<PlayerFocus>();
        player.AddComponent<SousChefCommander>();

        // Create CarryPoint child under PlayerCameraRoot
        var cameraRoot = player.transform.Find("PlayerCameraRoot");
        if (cameraRoot != null)
        {
            var carryPointGo = new GameObject("CarryPoint");
            carryPointGo.transform.SetParent(cameraRoot);
            carryPointGo.transform.localPosition = new Vector3(0f, -0.15f, 0.6f);
            carryPointGo.transform.localRotation = Quaternion.identity;
            playerCarry.carryPoint = carryPointGo.transform;
            playerCarry.carriableLayers = ~0; // Everything
        }

        var fps = player.GetComponent<StarterAssets.FirstPersonController>();
        if (fps != null)
        {
            fps.GroundLayers |= (1 << 0);
        }

        // 7. Place a test carriable cube in the kitchen
        var testCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        testCube.name = "TestCarriable_Ingredient";
        testCube.transform.position = new Vector3(2f, spawnY, 2f);
        testCube.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
        var testRb = testCube.AddComponent<Rigidbody>();
        testRb.mass = 1f;
        testCube.AddComponent<Carriable>();
        Undo.RegisterCreatedObjectUndo(testCube, "Place Kitchen Player");
        Debug.Log("Test carriable placed at " + testCube.transform.position);

        Debug.Log("Kitchen player setup complete! Press Play to test.");
    }
}
