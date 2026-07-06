using System.Collections.Generic;
using UnityEngine;

public static class CookingUtensilFactory
{
    private const float UtensilScale = 0.55f;
    private static readonly Vector3 PotOrigin = new(0f, 0.42f, 0f);
    private static readonly Vector3 PanOrigin = new(0f, 0.22f, 0f);

    private static readonly Color Steel = new(0.62f, 0.66f, 0.68f);
    private static readonly Color DarkSteel = new(0.14f, 0.15f, 0.16f);
    private static readonly Color NonStick = new(0.05f, 0.055f, 0.06f);
    private static readonly Color Handle = new(0.08f, 0.075f, 0.065f);
    private static readonly Color BowlOuter = new(0.95f, 0.38f, 0.20f);
    private static readonly Color BowlInner = new(0.98f, 0.88f, 0.72f);

    public static GameObject CreatePot(Vector3 position, Transform parent = null)
    {
        var root = CreateRoot("Pot", position, parent, 1.35f,
            "Pot",
            new[] { "pot", "the pot", "cooking pot", "stock pot", "saucepan", "boiling pot", "boil" });

        AddPotWalls(root);
        AddCylinder(root, "Pot Interior Bottom", PotLocal(new Vector3(0f, 0.16f, 0f)), new Vector3(0.62f, 0.02f, 0.62f), DarkSteel, createCollider: false);
        AddRim(root, 0.39f, 0.53f - PotOrigin.y, 18, 0.055f, Steel, createCollider: false);
        AddCylinder(root, "Pot Base", PotLocal(new Vector3(0f, 0.03f, 0f)), new Vector3(0.58f, 0.035f, 0.58f), DarkSteel, createCollider: false);

        AddCapsule(root, "Left Handle", PotLocal(new Vector3(-0.48f, 0.32f, 0f)), Vector3.forward, 0.34f, 0.06f, DarkSteel, createCollider: false);
        AddCapsule(root, "Right Handle", PotLocal(new Vector3(0.48f, 0.32f, 0f)), Vector3.forward, 0.34f, 0.06f, DarkSteel, createCollider: false);
        AddCapsule(root, "Left Handle Grip", PotLocal(new Vector3(-0.58f, 0.32f, 0f)), Vector3.forward, 0.24f, 0.04f, Handle, createCollider: false);
        AddCapsule(root, "Right Handle Grip", PotLocal(new Vector3(0.58f, 0.32f, 0f)), Vector3.forward, 0.24f, 0.04f, Handle, createCollider: false);

        AddPotCollision(root);
        root.GetComponent<Rigidbody>().centerOfMass = Vector3.zero;
        AddContainer(root, "Pot Contents", PotLocal(new Vector3(0f, 0.17f, 0f)), maxContainedWorldSize: 0.32f, interactionCircleLocalOffset: PotLocal(new Vector3(0f, 0.54f, 0f)), interactionCircleRadius: 0.35f);

        return root;
    }

    public static GameObject CreatePan(Vector3 position, Transform parent = null)
    {
        var root = CreateRoot("Pan", position, parent, 1.1f,
            "Pan",
            new[] { "pan", "the pan", "frying pan", "skillet", "saute pan", "cook pan", "fry" });

        AddCylinder(root, "Pan Body", PanLocal(new Vector3(0f, 0.12f, 0f)), new Vector3(0.84f, 0.09f, 0.84f), DarkSteel, createCollider: false);
        AddCylinder(root, "Pan Inner Surface", PanLocal(new Vector3(0f, 0.22f, 0f)), new Vector3(0.72f, 0.018f, 0.72f), NonStick, createCollider: false);
        AddRim(root, 0.43f, 0.25f - PanOrigin.y, 20, 0.045f, Steel, createCollider: false);
        AddCylinder(root, "Pan Base Plate", PanLocal(new Vector3(0f, 0.025f, 0f)), new Vector3(0.56f, 0.025f, 0.56f), Steel, createCollider: false);

        AddCapsule(root, "Pan Handle", PanLocal(new Vector3(0f, 0.16f, -0.72f)), Vector3.back, 0.92f, 0.07f, Handle, createCollider: false);
        AddCapsule(root, "Pan Handle Metal Neck", PanLocal(new Vector3(0f, 0.16f, -0.42f)), Vector3.back, 0.24f, 0.08f, Steel, createCollider: false);
        AddCylinder(root, "Pan Handle Hanging Hole", PanLocal(new Vector3(0f, 0.16f, -1.15f)), new Vector3(0.08f, 0.01f, 0.08f), DarkSteel, Quaternion.Euler(90f, 0f, 0f), createCollider: false);
        AddPanCollision(root);
        root.GetComponent<Rigidbody>().centerOfMass = Vector3.zero;

        AddContainer(root, "Pan Contents", PanLocal(new Vector3(0f, 0.31f, 0f)), maxContainedWorldSize: 0.34f, interactionCircleLocalOffset: PanLocal(new Vector3(0f, 0.36f, 0f)), interactionCircleRadius: 0.38f);

        return root;
    }

    private static CookwareContainer AddContainer(GameObject root, string name, Vector3 localPosition, int maxItems = 0, float maxContainedWorldSize = 0.18f, Vector3? interactionCircleLocalOffset = null, float interactionCircleRadius = 0.24f)
    {
        var contents = new GameObject(name);
        contents.transform.SetParent(root.transform, false);
        contents.transform.localPosition = localPosition;
        contents.transform.localRotation = Quaternion.identity;
        contents.transform.localScale = Vector3.one;

        var container = root.AddComponent<CookwareContainer>();
        container.SetContentRoot(contents.transform);
        container.SetMaxItems(maxItems);
        container.SetMaxContainedWorldSize(maxContainedWorldSize);
        container.SetInteractionCircle(interactionCircleLocalOffset ?? localPosition, interactionCircleRadius);
        return container;
    }

    public static GameObject CreateMixingBowl(Vector3 position, Transform parent = null)
    {
        var root = CreateRoot("Mixing Bowl", position, parent, 0.95f,
            "Mixing Bowl",
            new[] { "mixing bowl", "the mixing bowl", "bowl", "the bowl", "mix bowl", "mixing vessel", "stir bowl" });

        AddSphere(root, "Rounded Bowl Body", new Vector3(0f, 0.23f, 0f), new Vector3(0.86f, 0.36f, 0.86f), BowlOuter);
        AddCylinder(root, "Bowl Cutaway Shadow", new Vector3(0f, 0.38f, 0f), new Vector3(0.78f, 0.035f, 0.78f), BowlInner);
        AddSphere(root, "Bowl Inner Basin", new Vector3(0f, 0.43f, 0f), new Vector3(0.66f, 0.13f, 0.66f), BowlInner);
        AddRim(root, 0.45f, 0.54f, 20, 0.055f, BowlOuter);
        AddCylinder(root, "Bowl Foot Ring", new Vector3(0f, 0.045f, 0f), new Vector3(0.36f, 0.035f, 0.36f), BowlOuter);
        AddContainer(root, "Mixing Bowl Contents", new Vector3(0f, 0.34f, 0f), maxItems: 2, maxContainedWorldSize: 0.24f, interactionCircleLocalOffset: new Vector3(0f, 0.57f, 0f), interactionCircleRadius: 0.4f);

        return root;
    }

    private static GameObject CreateRoot(string name, Vector3 position, Transform parent, float mass, string displayName, string[] keywords)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = position;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one * UtensilScale;

        var rb = root.AddComponent<Rigidbody>();
        rb.mass = mass;

        root.AddComponent<Carriable>();

        var voice = root.AddComponent<VoiceObject>();
        voice.DisplayName = displayName;
        voice.Keywords = keywords;

        return root;
    }

    private static GameObject AddCylinder(GameObject root, string name, Vector3 localPosition, Vector3 localScale, Color color, bool createCollider = true)
    {
        return AddCylinder(root, name, localPosition, localScale, color, Quaternion.identity, createCollider);
    }

    private static GameObject AddCylinder(GameObject root, string name, Vector3 localPosition, Vector3 localScale, Color color, Quaternion localRotation, bool createCollider = true)
    {
        return AddPrimitive(root, name, PrimitiveType.Cylinder, localPosition, localRotation, localScale, color, createCollider);
    }

    private static GameObject AddSphere(GameObject root, string name, Vector3 localPosition, Vector3 localScale, Color color, bool createCollider = true)
    {
        return AddPrimitive(root, name, PrimitiveType.Sphere, localPosition, Quaternion.identity, localScale, color, createCollider);
    }

    private static GameObject AddCapsule(GameObject root, string name, Vector3 localPosition, Vector3 localDirection, float length, float thickness, Color color, bool createCollider = true)
    {
        var rotation = Quaternion.FromToRotation(Vector3.up, localDirection.normalized);
        return AddPrimitive(root, name, PrimitiveType.Capsule, localPosition, rotation, new Vector3(thickness, length * 0.5f, thickness), color, createCollider);
    }

    private static GameObject AddPrimitive(GameObject root, string name, PrimitiveType primitive, Vector3 localPosition, Quaternion localRotation, Vector3 localScale, Color color, bool createCollider = true)
    {
        var go = GameObject.CreatePrimitive(primitive);
        go.name = name;
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = localRotation;
        go.transform.localScale = localScale;

        var renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = CreateMaterial(color);

        if (!createCollider)
            DestroyGeneratedCollider(go);

        return go;
    }

    private static void AddRim(GameObject root, float radius, float y, int segmentCount, float thickness, Color color, bool createCollider = true)
    {
        float arcLength = 2f * Mathf.PI * radius / segmentCount * 0.78f;
        for (int i = 0; i < segmentCount; i++)
        {
            float angle = i * Mathf.PI * 2f / segmentCount;
            var position = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
            var tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            AddCapsule(root, $"Rim {i + 1:00}", position, tangent, arcLength, thickness, color, createCollider);
        }
    }

    private static Vector3 PotLocal(Vector3 visualLocalPosition)
    {
        return visualLocalPosition - PotOrigin;
    }

    private static void AddPotWalls(GameObject root)
    {
        const int segmentCount = 20;
        const float radius = 0.37f;
        const float height = 0.46f;
        const float centerY = 0.29f;
        const float thickness = 0.045f;

        float arcWidth = 2f * Mathf.PI * radius / segmentCount * 0.92f;
        for (int i = 0; i < segmentCount; i++)
        {
            float angle = i * Mathf.PI * 2f / segmentCount;
            var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var position = PotLocal(new Vector3(radial.x * radius, centerY, radial.z * radius));
            var rotation = Quaternion.LookRotation(radial, Vector3.up);
            AddPrimitive(root, $"Pot Wall {i + 1:00}", PrimitiveType.Cube, position, rotation, new Vector3(arcWidth, height, thickness), Steel, createCollider: false);
        }
    }

    private static Vector3 PanLocal(Vector3 visualLocalPosition)
    {
        return visualLocalPosition - PanOrigin;
    }

    private static void AddPotCollision(GameObject root)
    {
        const int segmentCount = 14;
        const float radius = 0.42f;
        const float height = 0.5f;
        const float centerY = 0.29f;
        const float thickness = 0.075f;
        float arcWidth = 2f * Mathf.PI * radius / segmentCount * 0.9f;

        for (int i = 0; i < segmentCount; i++)
        {
            float angle = i * Mathf.PI * 2f / segmentCount;
            var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var position = PotLocal(new Vector3(radial.x * radius, centerY, radial.z * radius));
            var rotation = Quaternion.LookRotation(radial, Vector3.up);
            AddBoxCollider(root, $"Pot Collision Wall {i + 1:00}", position, new Vector3(arcWidth, height, thickness), rotation);
        }

        var bottom = new GameObject("Pot Collision Bottom");
        bottom.transform.SetParent(root.transform, false);
        bottom.transform.localPosition = Vector3.zero;
        bottom.transform.localRotation = Quaternion.identity;
        bottom.transform.localScale = Vector3.one;

        var bottomCollider = bottom.AddComponent<MeshCollider>();
        bottomCollider.sharedMesh = CreateCylinderCollisionMesh(0.42f, 0.07f, 18, PotLocal(new Vector3(0f, 0.07f, 0f)));
        bottomCollider.convex = true;

        AddBoxCollider(root, "Pot Collision Left Handle", PotLocal(new Vector3(-0.57f, 0.32f, 0f)), new Vector3(0.18f, 0.16f, 0.34f));
        AddBoxCollider(root, "Pot Collision Right Handle", PotLocal(new Vector3(0.57f, 0.32f, 0f)), new Vector3(0.18f, 0.16f, 0.34f));
    }

    private static void AddPanCollision(GameObject root)
    {
        var body = new GameObject("Pan Collision Body");
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.identity;
        body.transform.localScale = Vector3.one;

        var bodyCollider = body.AddComponent<MeshCollider>();
        bodyCollider.sharedMesh = CreateCylinderCollisionMesh(0.46f, 0.18f, 18, PanLocal(new Vector3(0f, 0.13f, 0f)));
        bodyCollider.convex = true;

        var handleCollider = AddBoxCollider(root, "Pan Collision Handle", PanLocal(new Vector3(0f, 0.16f, -0.78f)), new Vector3(0.16f, 0.12f, 0.92f));
        handleCollider.center = Vector3.zero;
    }

    private static BoxCollider AddBoxCollider(GameObject root, string name, Vector3 localPosition, Vector3 size)
    {
        return AddBoxCollider(root, name, localPosition, size, Quaternion.identity);
    }

    private static BoxCollider AddBoxCollider(GameObject root, string name, Vector3 localPosition, Vector3 size, Quaternion localRotation)
    {
        var handle = new GameObject(name);
        handle.transform.SetParent(root.transform, false);
        handle.transform.localPosition = localPosition;
        handle.transform.localRotation = localRotation;
        handle.transform.localScale = Vector3.one;

        var handleCollider = handle.AddComponent<BoxCollider>();
        handleCollider.size = size;
        handleCollider.center = Vector3.zero;
        return handleCollider;
    }

    private static Mesh CreateCylinderCollisionMesh(float radius, float height, int segments, Vector3 center)
    {
        var vertices = new Vector3[segments * 2 + 2];
        int bottomCenterIndex = segments * 2;
        int topCenterIndex = bottomCenterIndex + 1;
        float halfHeight = height * 0.5f;

        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;
            vertices[i] = center + new Vector3(x, -halfHeight, z);
            vertices[i + segments] = center + new Vector3(x, halfHeight, z);
        }

        vertices[bottomCenterIndex] = center + Vector3.down * halfHeight;
        vertices[topCenterIndex] = center + Vector3.up * halfHeight;

        var triangles = new List<int>(segments * 12);
        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments;

            triangles.Add(i);
            triangles.Add(i + segments);
            triangles.Add(next + segments);

            triangles.Add(i);
            triangles.Add(next + segments);
            triangles.Add(next);

            triangles.Add(bottomCenterIndex);
            triangles.Add(next);
            triangles.Add(i);

            triangles.Add(topCenterIndex);
            triangles.Add(i + segments);
            triangles.Add(next + segments);
        }

        var mesh = new Mesh
        {
            name = "PanCollisionMesh",
            vertices = vertices,
            triangles = triangles.ToArray()
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void DestroyGeneratedCollider(GameObject go)
    {
        var collider = go.GetComponent<Collider>();
        if (collider == null) return;

        if (Application.isPlaying)
            Object.Destroy(collider);
        else
            Object.DestroyImmediate(collider);
    }

    private static Material CreateMaterial(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            shader = Shader.Find("Diffuse");

        var material = new Material(shader);
        material.color = color;
        return material;
    }
}
