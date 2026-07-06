using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class KitchenColorSetup
{
    static KitchenColorSetup()
    {
        // Delay one frame to ensure scene is fully loaded
        EditorApplication.delayCall += ApplyColors;
    }

    static void ApplyColors()
    {
        // Wall color - cream
        Color wallColor = new Color(0.94f, 0.92f, 0.86f);
        string[] walls = { "Wall_North", "Wall_East", "Wall_West", "Wall_South_L", "Wall_South_R" };
        foreach (var w in walls)
        {
            var go = GameObject.Find(w);
            if (go != null) go.GetComponent<Renderer>().material.color = wallColor;
        }

        // Floor - warm light gray
        SetColor("Floor", new Color(0.82f, 0.78f, 0.72f));

        // Ceiling - light gray
        SetColor("Ceiling", new Color(0.9f, 0.9f, 0.9f));

        // Cooking Station - Red tones
        SetColor("Stove_Body", new Color(0.65f, 0.12f, 0.08f));
        SetColor("Stove_Top", new Color(0.15f, 0.15f, 0.15f));
        Color burnerColor = new Color(0.9f, 0.25f, 0.08f);
        SetColor("Burner_FL", burnerColor);
        SetColor("Burner_FR", burnerColor);
        SetColor("Burner_BL", burnerColor);
        SetColor("Burner_BR", burnerColor);

        // Prep Station - Blue tones
        SetColor("Counter_Body", new Color(0.18f, 0.45f, 0.78f));
        SetColor("Sink", new Color(0.08f, 0.25f, 0.65f));
        SetColor("Cutting_Board", new Color(0.65f, 0.5f, 0.25f));

        // Storage Station - White/gray tones
        SetColor("Storage_Counter", new Color(0.88f, 0.88f, 0.88f));
        SetColor("Shelf_1", new Color(0.82f, 0.82f, 0.82f));
        SetColor("Shelf_2", new Color(0.82f, 0.82f, 0.82f));
        SetColor("Fridge", new Color(0.84f, 0.84f, 0.88f));

        // Serving Station - Green tones
        SetColor("Serving_Counter", new Color(0.18f, 0.65f, 0.28f));
        SetColor("Pass_Top", new Color(0.25f, 0.75f, 0.35f));

        // Mark scene dirty so colors persist
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Debug.Log("Kitchen colors applied! (Editor script)");
    }

    static void SetColor(string name, Color color)
    {
        var go = GameObject.Find(name);
        if (go != null)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.material.color = color;
        }
    }
}
