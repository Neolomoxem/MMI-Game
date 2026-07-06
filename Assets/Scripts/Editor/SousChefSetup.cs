using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

/// <summary>
/// Editor tools for quickly adding sous chefs to the kitchen scene.
/// </summary>
public static class SousChefSetup
{
    private const string MenuRoot = "Tools/Sous Chef/";

    [MenuItem(MenuRoot + "Add Sous Chef", priority = 0)]
    static void AddSousChef()
    {
        // Find the floor to determine spawn height
        var floor = GameObject.Find("Floor");
        var spawnY = 1f;
        var spawnPos = Vector3.zero;
        if (floor != null)
        {
            spawnY = floor.transform.position.y + 1f;
            // Spawn near the center of the kitchen, slightly offset
            spawnPos = new Vector3(Random.Range(-1.5f, 1.5f), spawnY, Random.Range(-1.5f, 1.5f));
        }

        // Create the sous chef GameObject
        var sousChef = new GameObject("SousChef");
        sousChef.transform.position = spawnPos;
        Undo.RegisterCreatedObjectUndo(sousChef, "Add Sous Chef");

        // Add a visible body (capsule) — white toque / chef look
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(sousChef.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
        Undo.RegisterCreatedObjectUndo(body, "Add Sous Chef Body");

        // Give the body a chef-white material
        var renderer = body.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(0.95f, 0.95f, 0.95f)
            };
        }

        // Add a small sphere on top like a chef hat
        var hat = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hat.name = "Hat";
        hat.transform.SetParent(sousChef.transform, false);
        hat.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        hat.transform.localScale = new Vector3(0.5f, 0.35f, 0.5f);
        Undo.RegisterCreatedObjectUndo(hat, "Add Sous Chef Hat");
        var hatRenderer = hat.GetComponent<Renderer>();
        if (hatRenderer != null)
        {
            hatRenderer.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(1f, 1f, 1f)
            };
        }

        // Remove colliders from visual children (NavMeshAgent handles movement)
        Object.DestroyImmediate(body.GetComponent<Collider>());
        Object.DestroyImmediate(hat.GetComponent<Collider>());

        // Add NavMeshAgent
        var agent = sousChef.AddComponent<NavMeshAgent>();
        agent.speed = 1.5f;
        agent.acceleration = 8f;
        agent.angularSpeed = 360f;
        agent.stoppingDistance = 0.2f;
        agent.radius = 0.35f;
        agent.height = 1.8f;
        agent.baseOffset = 0f;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;

        // Add the SousChefAI component
        sousChef.AddComponent<SousChefAI>();

        // Create carry point child (chest height, slightly forward)
        var carryPointGo = new GameObject("CarryPoint");
        carryPointGo.transform.SetParent(sousChef.transform, false);
        carryPointGo.transform.localPosition = new Vector3(0f, 1.1f, 0.35f);
        carryPointGo.transform.localRotation = Quaternion.identity;
        Undo.RegisterCreatedObjectUndo(carryPointGo, "Add Sous Chef CarryPoint");

        // Add the SousChefCarry component
        var carry = sousChef.AddComponent<SousChefCarry>();
        carry.carryPoint = carryPointGo.transform;

        // Add a CapsuleCollider for basic physics presence
        var col = sousChef.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 0.9f, 0f);
        col.radius = 0.35f;
        col.height = 1.8f;

        // Add a Rigidbody (kinematic — NavMeshAgent controls position)
        var rb = sousChef.AddComponent<Rigidbody>();
        rb.isKinematic = true;

        // Add VoiceSubject on the Body so focus/reticle uses the visual center
        var voiceSubject = body.AddComponent<VoiceSubject>();
        voiceSubject.DisplayName = "Sous Chef";
        voiceSubject.Keywords = new[] { "sous chef", "sous", "chef", "helper", "assistant" };

        // Select the new object
        Selection.activeGameObject = sousChef;

        Debug.Log($"[SousChefSetup] Created '{sousChef.name}' at {spawnPos}. " +
                  "Don't forget to bake the NavMesh (Window > AI > Navigation > Bake)!");
    }

    [MenuItem(MenuRoot + "Add Waypoint", priority = 1)]
    static void AddWaypoint()
    {
        var waypoint = new GameObject("Waypoint");
        waypoint.transform.position = SceneView.lastActiveSceneView?.pivot ?? Vector3.zero;

        // Visual indicator
        var iconContent = EditorGUIUtility.IconContent("sv_label_3");
        if (iconContent != null)
        {
            EditorGUIUtility.SetIconForObject(waypoint, (Texture2D)iconContent.image);
        }

        Undo.RegisterCreatedObjectUndo(waypoint, "Add Waypoint");
        Selection.activeGameObject = waypoint;
        Debug.Log($"[SousChefSetup] Created waypoint '{waypoint.name}'. " +
                  "Drag it into a SousChefAI's Waypoints array, or parent it under a SousChef.");
    }

    [MenuItem(MenuRoot + "Bake NavMesh", priority = 20)]
    static void BakeNavMesh()
    {
        // Open the Navigation window
        EditorApplication.ExecuteMenuItem("Window/AI/Navigation");

        Debug.Log("[SousChefSetup] Opening Navigation window. " +
                  "1) Select surfaces to mark as 'Navigation Static' or add NavMeshSurface components. " +
                  "2) Go to the 'Bake' tab and click 'Bake'.");
    }

    [MenuItem(MenuRoot + "Add NavMesh Surface to Floor", priority = 21)]
    static void AddNavMeshSurface()
    {
        var floor = GameObject.Find("Floor");
        if (floor == null)
        {
            Debug.LogError("[SousChefSetup] No 'Floor' GameObject found in the scene!");
            return;
        }

        var existingSurface = floor.GetComponent<NavMeshSurface>();
        if (existingSurface != null)
        {
            Debug.Log("[SousChefSetup] Floor already has a NavMeshSurface component. Opening Navigation window.");
            EditorApplication.ExecuteMenuItem("Window/AI/Navigation");
            return;
        }

        Undo.AddComponent<NavMeshSurface>(floor);
        Debug.Log($"[SousChefSetup] Added NavMeshSurface to '{floor.name}'. " +
                  "Now use Tools > Sous Chef > Bake NavMesh to open the Navigation window and bake.");
    }
}
