using System.Collections.Generic;
using UnityEngine;

public static class CookingObjectFactory
{
    private const float FoodScale = 1f;

    private static readonly Color SteakRaw = new(0.58f, 0.12f, 0.12f);
    private static readonly Color SteakCooked = new(0.42f, 0.20f, 0.10f);
    private static readonly Color SteakFried = new(0.24f, 0.12f, 0.055f);
    private static readonly Color SteakBurnt = new(0.055f, 0.04f, 0.032f);

    private static readonly Color EggRaw = new(1f, 0.96f, 0.78f);
    private static readonly Color EggCooked = new(1f, 0.92f, 0.44f);
    private static readonly Color EggFried = new(0.96f, 0.94f, 0.82f);
    private static readonly Color EggBurnt = new(0.18f, 0.12f, 0.06f);

    private static readonly Color TofuRaw = new(0.92f, 0.88f, 0.76f);
    private static readonly Color TofuCooked = new(0.86f, 0.72f, 0.48f);
    private static readonly Color TofuFried = new(0.72f, 0.46f, 0.20f);
    private static readonly Color TofuBurnt = new(0.10f, 0.075f, 0.045f);

    public static GameObject CreateSteak(Vector3 position, Transform parent = null)
    {
        var root = CreateCookingRoot(
            "Steak",
            position,
            parent,
            CookingObjectKind.Steak,
            "Steak",
            new[] { "steak", "the steak", "beef", "meat", "sirloin" },
            1.1f,
            9f,
            18f,
            SteakRaw,
            SteakCooked,
            SteakFried,
            SteakBurnt);

        var body = AddPrimitive(root, "Steak Body", PrimitiveType.Cube, new Vector3(0f, 0.055f, 0f), Quaternion.Euler(0f, 12f, 0f), new Vector3(0.42f, 0.09f, 0.28f), SteakRaw);
        var endA = AddPrimitive(root, "Steak Rounded End A", PrimitiveType.Sphere, new Vector3(-0.19f, 0.057f, 0.01f), Quaternion.identity, new Vector3(0.20f, 0.055f, 0.27f), SteakRaw);
        var endB = AddPrimitive(root, "Steak Rounded End B", PrimitiveType.Sphere, new Vector3(0.19f, 0.057f, -0.01f), Quaternion.identity, new Vector3(0.20f, 0.055f, 0.27f), SteakRaw);
        AddPrimitive(root, "Steak Fat Cap", PrimitiveType.Cube, new Vector3(0.01f, 0.107f, 0.14f), Quaternion.Euler(0f, 12f, 0f), new Vector3(0.34f, 0.018f, 0.035f), new Color(0.95f, 0.72f, 0.55f));

        FinalizeCookingObject(root, CookingObjectKind.Steak, "Steak", 9f, 18f, SteakRaw, SteakCooked, SteakFried, SteakBurnt, Renderers(body, endA, endB));
        return root;
    }

    public static GameObject CreateEggs(Vector3 position, Transform parent = null)
    {
        var root = CreateCookingRoot(
            "Eggs",
            position,
            parent,
            CookingObjectKind.Eggs,
            "Eggs",
            new[] { "eggs", "egg", "the eggs", "the egg", "fried eggs" },
            0.7f,
            6f,
            13f,
            EggRaw,
            EggCooked,
            EggFried,
            EggBurnt);

        var whiteA = AddPrimitive(root, "Egg White A", PrimitiveType.Sphere, new Vector3(-0.075f, 0.035f, 0f), Quaternion.identity, new Vector3(0.28f, 0.028f, 0.22f), EggRaw);
        var whiteB = AddPrimitive(root, "Egg White B", PrimitiveType.Sphere, new Vector3(0.085f, 0.035f, 0.015f), Quaternion.identity, new Vector3(0.24f, 0.026f, 0.20f), EggRaw);
        AddPrimitive(root, "Egg Yolk A", PrimitiveType.Sphere, new Vector3(-0.075f, 0.068f, 0.012f), Quaternion.identity, new Vector3(0.09f, 0.036f, 0.09f), new Color(1f, 0.74f, 0.05f));
        AddPrimitive(root, "Egg Yolk B", PrimitiveType.Sphere, new Vector3(0.095f, 0.066f, -0.005f), Quaternion.identity, new Vector3(0.08f, 0.032f, 0.08f), new Color(1f, 0.72f, 0.04f));

        FinalizeCookingObject(root, CookingObjectKind.Eggs, "Eggs", 6f, 13f, EggRaw, EggCooked, EggFried, EggBurnt, Renderers(whiteA, whiteB));
        return root;
    }

    public static GameObject CreateTofu(Vector3 position, Transform parent = null)
    {
        var root = CreateCookingRoot(
            "Tofu",
            position,
            parent,
            CookingObjectKind.Tofu,
            "Tofu",
            new[] { "tofu", "the tofu", "bean curd", "soy", "tofu block" },
            0.85f,
            7f,
            15f,
            TofuRaw,
            TofuCooked,
            TofuFried,
            TofuBurnt);

        var block = AddPrimitive(root, "Tofu Block", PrimitiveType.Cube, new Vector3(0f, 0.07f, 0f), Quaternion.Euler(0f, -8f, 0f), new Vector3(0.28f, 0.14f, 0.28f), TofuRaw);
        var top = AddPrimitive(root, "Tofu Top Surface", PrimitiveType.Cube, new Vector3(0f, 0.145f, 0f), Quaternion.Euler(0f, -8f, 0f), new Vector3(0.255f, 0.01f, 0.255f), new Color(0.98f, 0.95f, 0.84f), createCollider: false);
        AddPrimitive(root, "Tofu Scored Line A", PrimitiveType.Cube, new Vector3(0f, 0.153f, 0f), Quaternion.Euler(0f, -8f, 0f), new Vector3(0.012f, 0.006f, 0.25f), new Color(0.78f, 0.72f, 0.60f), createCollider: false);
        AddPrimitive(root, "Tofu Scored Line B", PrimitiveType.Cube, new Vector3(0f, 0.154f, 0f), Quaternion.Euler(0f, 82f, 0f), new Vector3(0.012f, 0.006f, 0.25f), new Color(0.78f, 0.72f, 0.60f), createCollider: false);

        FinalizeCookingObject(root, CookingObjectKind.Tofu, "Tofu", 7f, 15f, TofuRaw, TofuCooked, TofuFried, TofuBurnt, Renderers(block, top));
        return root;
    }

    private static GameObject CreateCookingRoot(
        string name,
        Vector3 position,
        Transform parent,
        CookingObjectKind kind,
        string displayName,
        string[] keywords,
        float mass,
        float cookSeconds,
        float burnSeconds,
        Color rawColor,
        Color cookedColor,
        Color friedColor,
        Color burntColor)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = position;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one * FoodScale;

        var rb = root.AddComponent<Rigidbody>();
        rb.mass = mass;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.linearDamping = 0.35f;
        rb.angularDamping = 0.8f;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        var carriable = root.AddComponent<Carriable>();
        carriable.throwForce = 2f;

        var voice = root.AddComponent<VoiceObject>();
        voice.DisplayName = displayName;
        voice.Keywords = keywords;

        var cookingObject = root.AddComponent<CookingObject>();
        cookingObject.Configure(kind, displayName, cookSeconds, burnSeconds, rawColor, cookedColor, friedColor, burntColor, System.Array.Empty<Renderer>());

        return root;
    }

    private static void FinalizeCookingObject(
        GameObject root,
        CookingObjectKind kind,
        string displayName,
        float cookSeconds,
        float burnSeconds,
        Color rawColor,
        Color cookedColor,
        Color friedColor,
        Color burntColor,
        Renderer[] renderers)
    {
        var cookingObject = root.GetComponent<CookingObject>();
        cookingObject.Configure(kind, displayName, cookSeconds, burnSeconds, rawColor, cookedColor, friedColor, burntColor, renderers);
    }

    private static Renderer[] Renderers(params GameObject[] objects)
    {
        var renderers = new List<Renderer>();
        foreach (var go in objects)
        {
            if (go == null)
            {
                continue;
            }

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderers.Add(renderer);
            }
        }

        return renderers.ToArray();
    }

    private static GameObject AddPrimitive(
        GameObject root,
        string name,
        PrimitiveType primitive,
        Vector3 localPosition,
        Quaternion localRotation,
        Vector3 localScale,
        Color color,
        bool createCollider = true)
    {
        var go = GameObject.CreatePrimitive(primitive);
        go.name = name;
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = localRotation;
        go.transform.localScale = localScale;
        go.GetComponent<Renderer>().sharedMaterial = CreateMaterial(color);

        if (!createCollider)
        {
            DestroyGeneratedCollider(go);
        }

        return go;
    }

    private static Material CreateMaterial(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            shader = Shader.Find("Diffuse");
        }

        var material = new Material(shader);
        material.color = color;
        return material;
    }

    private static void DestroyGeneratedCollider(GameObject go)
    {
        var collider = go.GetComponent<Collider>();
        if (collider == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Object.Destroy(collider);
        }
        else
        {
            Object.DestroyImmediate(collider);
        }
    }
}
