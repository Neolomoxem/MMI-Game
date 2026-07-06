using UnityEngine;

public class InteractionCircleRenderer : MonoBehaviour
{
    [SerializeField] private int segmentCount = 64;
    [SerializeField] private float lineWidth = 0.018f;
    [SerializeField] private Color defaultColor = new(0.25f, 0.85f, 1f, 0.95f);

    private LineRenderer lineRenderer;
    private Material material;

    private void Awake()
    {
        EnsureRenderer();
        Hide();
    }

    public void Show(Vector3 center, Vector3 normal, float radius)
    {
        Show(center, normal, radius, defaultColor);
    }

    public void Show(Vector3 center, Vector3 normal, float radius, Color color)
    {
        EnsureRenderer();

        normal = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
        radius = Mathf.Max(0.03f, radius);

        if (material != null)
        {
            material.color = color;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
        }

        Vector3 tangent = Vector3.Cross(normal, Vector3.up);
        if (tangent.sqrMagnitude < 0.0001f)
        {
            tangent = Vector3.Cross(normal, Vector3.right);
        }

        tangent.Normalize();
        Vector3 bitangent = Vector3.Cross(normal, tangent).normalized;
        Vector3 liftedCenter = center + normal * 0.012f;

        lineRenderer.positionCount = segmentCount + 1;
        for (int i = 0; i <= segmentCount; i++)
        {
            float angle = i / (float)segmentCount * Mathf.PI * 2f;
            Vector3 point = liftedCenter + (Mathf.Cos(angle) * tangent + Mathf.Sin(angle) * bitangent) * radius;
            lineRenderer.SetPosition(i, point);
        }

        lineRenderer.enabled = true;
    }

    public void Hide()
    {
        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
        }
    }

    private void EnsureRenderer()
    {
        if (lineRenderer != null)
        {
            return;
        }

        var go = new GameObject("InteractionCircle");
        go.transform.SetParent(transform, false);

        lineRenderer = go.AddComponent<LineRenderer>();
        lineRenderer.useWorldSpace = true;
        lineRenderer.loop = false;
        lineRenderer.widthMultiplier = lineWidth;
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;
        lineRenderer.textureMode = LineTextureMode.Stretch;

        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        material = new Material(shader) { color = defaultColor };
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", defaultColor);
        }

        lineRenderer.sharedMaterial = material;
    }
}
