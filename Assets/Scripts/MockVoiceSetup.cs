using UnityEngine;

/// <summary>
/// Creates mock voice-commandable objects at runtime for testing.
/// Does nothing if objects already exist in the scene.
/// </summary>
public static class MockVoiceSetup
{
    // [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Setup()
    {
        // Only run if no non-utensil VoiceObjects exist yet.
        // Default utensils may be bootstrapped before this method, and should not block mock ingredients.
        if (HasNonUtensilVoiceObjects()) return;
        Debug.Log("[MockVoice] Creating test objects...");

        // ── Sous Chef Peter ──
        CreateCharacter("SousChef_Peter", new Vector3(-2f, 0.5f, 2f),
            new Vector3(0.6f, 1.2f, 0.6f), PrimitiveType.Capsule,
            new Color(0.2f, 0.3f, 0.9f),
            addSubject: true, displayName: "Sous Chef Peter",
            keywords: new[] { "peter", "chef", "sous chef", "him", "cook", "the chef" });

        // ── Ingredients ──
        CreateItem("Tomato", new Vector3(1.5f, 0.35f, 2f),
            0.3f, PrimitiveType.Sphere, Color.red,
            new[] { "tomato", "tomatoes", "the tomato", "red fruit" });

        CreateItem("Lettuce", new Vector3(2.2f, 0.35f, 2f),
            0.3f, PrimitiveType.Sphere, Color.green,
            new[] { "lettuce", "the lettuce", "salad", "leaf", "greens" });

        CreateItem("Onion", new Vector3(2.9f, 0.35f, 2f),
            0.3f, PrimitiveType.Sphere, new Color(0.95f, 0.9f, 0.7f),
            new[] { "onion", "onions", "the onion", "white onion" });

        CreateItem("Cheese", new Vector3(1.5f, 0.35f, 2.7f),
            0.25f, PrimitiveType.Cube, new Color(1f, 0.85f, 0.2f),
            new[] { "cheese", "the cheese", "cheddar" });

        CreateItem("Bread", new Vector3(2.2f, 0.35f, 2.7f),
            0.28f, PrimitiveType.Cube, new Color(0.85f, 0.65f, 0.35f),
            new[] { "bread", "the bread", "loaf", "baguette" });

        // ── Utensils ──
        CreateItem("Knife", new Vector3(0.3f, 0.55f, 3f),
            new Vector3(0.04f, 0.2f, 0.04f), PrimitiveType.Capsule, Color.gray,
            new[] { "knife", "the knife", "blade", "cut" });

        if (GameObject.Find("Pan") == null)
        {
            CookingUtensilFactory.CreatePan(new Vector3(-0.5f, 0.55f, 3f));
        }

        CreateItem("CuttingBoard", new Vector3(1.5f, 0.08f, 1f),
            new Vector3(0.7f, 0.04f, 0.4f), PrimitiveType.Cube, new Color(0.55f, 0.35f, 0.15f),
            new[] { "cutting board", "the board", "chopping board" });

        Debug.Log("[MockVoice] Test objects ready. Press Play and say 'Pierre chop the tomato'!");
    }

    private static bool HasNonUtensilVoiceObjects()
    {
        foreach (var voiceObject in Object.FindObjectsByType<VoiceObject>())
        {
            if (voiceObject == null) continue;
            var name = voiceObject.DisplayName;
            if (name == "Pot" || name == "Pan" || name == "Mixing Bowl")
                continue;
            if (voiceObject.GetComponent<CookingObject>() != null)
                continue;

            return true;
        }

        return false;
    }

    private static void CreateCharacter(string name, Vector3 pos, Vector3 scale,
        PrimitiveType shape, Color color, bool addSubject, string displayName, string[] keywords)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().material.color = color;

        if (addSubject)
        {
            var vs = go.AddComponent<VoiceSubject>();
            vs.DisplayName = displayName;
            vs.Keywords = keywords;
        }
    }

    private static void CreateItem(string name, Vector3 pos, float uniformScale,
        PrimitiveType shape, Color color, string[] keywords)
    {
        CreateItem(name, pos, Vector3.one * uniformScale, shape, color, keywords);
    }

    private static void CreateItem(string name, Vector3 pos, Vector3 scale,
        PrimitiveType shape, Color color, string[] keywords)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().material.color = color;

        // Make it pick-up-able
        go.AddComponent<Carriable>();

        var vo = go.AddComponent<VoiceObject>();
        vo.DisplayName = name;
        vo.Keywords = keywords;
    }
}
