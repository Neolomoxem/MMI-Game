using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class WizardsLairGenerator : MonoBehaviour
{
    [MenuItem("Tools/Generate Wizard's Lair")]
    public static void Generate()
    {
        var objectsToKeep = new HashSet<string> {
            "Directional Light", "Global Volume", "PlayerCapsule", "MainCamera", "PlayerFollowCamera", "PDA_Canvas"
        };

        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();

        // 1. Cleanup Scene
        foreach (var go in roots)
        {
            if (!objectsToKeep.Contains(go.name) && go.name != "WizardsLair")
            {
                DestroyImmediate(go);
            }
        }

        var oldLair = GameObject.Find("WizardsLair");
        if (oldLair != null) DestroyImmediate(oldLair);

        // 2. Generate Lair Container
        var lair = new GameObject("WizardsLair");

        // Floor
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.name = "Floor";
        floor.transform.parent = lair.transform;
        floor.transform.localScale = new Vector3(20, 0.1f, 20);
        floor.transform.position = new Vector3(0, 0, 0);
        
        DestroyImmediate(floor.GetComponent<Collider>());
        var floorCollider = floor.AddComponent<MeshCollider>();
        floorCollider.sharedMesh = floor.GetComponent<MeshFilter>().sharedMesh;

        // Cylinder Walls
        var walls = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        walls.name = "Walls";
        walls.transform.parent = lair.transform;
        walls.transform.localScale = new Vector3(20, 10, 20);
        walls.transform.position = new Vector3(0, 10, 0);

        // Invert normals for walls
        var meshFilter = walls.GetComponent<MeshFilter>();
        var mesh = meshFilter.sharedMesh;
        var newMesh = Instantiate(mesh);
        var normals = newMesh.normals;
        for (int i = 0; i < normals.Length; i++) normals[i] = -normals[i];
        var triangles = newMesh.triangles;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int temp = triangles[i + 0];
            triangles[i + 0] = triangles[i + 1];
            triangles[i + 1] = temp;
        }
        newMesh.normals = normals;
        newMesh.triangles = triangles;
        meshFilter.sharedMesh = newMesh;
        
        DestroyImmediate(walls.GetComponent<Collider>());
        var collider = walls.AddComponent<MeshCollider>();
        collider.sharedMesh = newMesh;

        // Apply basic materials
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = new Color(0.2f, 0.2f, 0.25f); // Dark wizardy stoneish color
        walls.GetComponent<MeshRenderer>().material = material;
        
        var floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        floorMat.color = new Color(0.3f, 0.3f, 0.35f);
        floor.GetComponent<MeshRenderer>().material = floorMat;


        // 3. Generate Box Tables
        var table1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        table1.name = "Table1";
        table1.transform.parent = lair.transform;
        table1.transform.localScale = new Vector3(2, 1, 1);
        table1.transform.position = new Vector3(3, 0.5f, 3);
        var table1Mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        table1Mat.color = new Color(0.4f, 0.2f, 0.1f); // Wood color
        table1.GetComponent<MeshRenderer>().material = table1Mat;

        var table2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        table2.name = "Table2";
        table2.transform.parent = lair.transform;
        table2.transform.localScale = new Vector3(1.5f, 1, 1.5f);
        table2.transform.position = new Vector3(-4, 0.5f, 2);
        var table2Mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        table2Mat.color = new Color(0.4f, 0.2f, 0.1f);
        table2.GetComponent<MeshRenderer>().material = table2Mat;

        // 4. Generate Placeholder Interactables (CookingObjects for reference)
        var obj1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj1.name = "ReferenceObj1";
        obj1.transform.parent = lair.transform;
        obj1.transform.position = new Vector3(3, 1.25f, 3);
        obj1.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        var obj1Mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        obj1Mat.color = Color.magenta;
        obj1.GetComponent<MeshRenderer>().material = obj1Mat;
        obj1.AddComponent<Rigidbody>();
        obj1.AddComponent<CookingObject>();
        obj1.AddComponent<Carriable>();
        obj1.AddComponent<FocusOutline>();

        var obj2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj2.name = "ReferenceObj2";
        obj2.transform.parent = lair.transform;
        obj2.transform.position = new Vector3(-4, 1.25f, 2);
        obj2.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        var obj2Mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        obj2Mat.color = Color.cyan;
        obj2.GetComponent<MeshRenderer>().material = obj2Mat;
        obj2.AddComponent<Rigidbody>();
        obj2.AddComponent<CookingObject>();
        obj2.AddComponent<Carriable>();
        obj2.AddComponent<FocusOutline>();

        Debug.Log("Wizard's Lair generated successfully.");
    }
}
