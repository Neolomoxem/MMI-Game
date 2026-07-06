using System.Collections.Generic;
using UnityEngine;

public class CookwareContainer : MonoBehaviour
{
    [Header("Container")]
    [SerializeField] private Transform contentRoot;
    [SerializeField] private int maxItems;
    [SerializeField] private float maxContainedWorldSize = 0.18f;
    [SerializeField] private float slotRadius = 0.14f;
    [SerializeField] private float slotHeightStep = 0.025f;
    [SerializeField] private bool preserveContainedScale;
    [SerializeField] private Vector3 interactionCircleLocalOffset = new(0f, 0.08f, 0f);
    [SerializeField] private float interactionCircleRadius = 0.24f;

    private readonly List<Carriable> _contents = new();

    public bool TryPlace(Carriable item)
    {
        if (!CanPlace(item))
            return false;

        if (contentRoot == null)
            contentRoot = transform;

        int slotIndex = _contents.Count;
        Vector3 localPosition = GetSlotPosition(slotIndex, _contents.Count + 1);
        Quaternion localRotation = Quaternion.Euler(0f, slotIndex * 37f, 0f);
        Vector3 localScale = preserveContainedScale ? item.transform.localScale : GetFittedLocalScale(item);
        localPosition.y += GetBottomOffsetForScale(item, localScale);

        item.PlaceInContainer(contentRoot, localPosition, localRotation, localScale);
        _contents.Add(item);
        LayoutContents();

        Debug.Log($"[CookwareContainer] Placed {item.name} in {name}");
        return true;
    }

    public bool CanPlace(Carriable item)
    {
        if (item == null || item.transform == transform || item.transform.IsChildOf(transform))
            return false;

        if (contentRoot == null)
            contentRoot = transform;

        CompactContents();
        return maxItems <= 0 || _contents.Count < maxItems;
    }

    public void SetContentRoot(Transform root)
    {
        contentRoot = root;
    }

    public void SetMaxItems(int count)
    {
        maxItems = Mathf.Max(0, count);
    }

    public void SetMaxContainedWorldSize(float size)
    {
        maxContainedWorldSize = Mathf.Max(0.01f, size);
    }

    public void SetPreserveContainedScale(bool preserveScale)
    {
        preserveContainedScale = preserveScale;
    }

    public void SetInteractionCircle(Vector3 localOffset, float radius)
    {
        interactionCircleLocalOffset = localOffset;
        interactionCircleRadius = Mathf.Max(0.03f, radius);
    }

    public void GetInteractionCircle(out Vector3 center, out Vector3 normal, out float radius)
    {
        center = transform.TransformPoint(interactionCircleLocalOffset);
        normal = transform.up;
        radius = interactionCircleRadius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
    }

    private Vector3 GetSlotPosition(int index, int count)
    {
        if (maxItems == 2 && count >= 2)
        {
            float x = index == 0 ? -slotRadius * 0.55f : slotRadius * 0.55f;
            return new Vector3(x, index * slotHeightStep, 0f);
        }

        if (index == 0)
            return Vector3.zero;

        float angle = index * 137.5f * Mathf.Deg2Rad;
        float radius = slotRadius * Mathf.Clamp01(index / 4f);
        return new Vector3(
            Mathf.Cos(angle) * radius,
            index * slotHeightStep,
            Mathf.Sin(angle) * radius);
    }

    private void LayoutContents()
    {
        CompactContents();

        for (int i = 0; i < _contents.Count; i++)
        {
            var item = _contents[i];
            Vector3 localPosition = GetSlotPosition(i, _contents.Count);
            localPosition.y += GetBottomOffsetForScale(item, item.transform.localScale);

            item.transform.localPosition = localPosition;
            item.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
        }
    }

    private void CompactContents()
    {
        _contents.RemoveAll(existing =>
            existing == null ||
            !existing.IsContained ||
            contentRoot == null ||
            !existing.transform.IsChildOf(contentRoot));
    }

    private Vector3 GetFittedLocalScale(Carriable item)
    {
        Vector3 currentLocalScale = item.transform.localScale;
        Bounds bounds = GetWorldBounds(item.gameObject);
        float largestWorldSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (largestWorldSize <= 0.0001f)
            return currentLocalScale;

        float parentScale = contentRoot != null
            ? Mathf.Max(contentRoot.lossyScale.x, contentRoot.lossyScale.y, contentRoot.lossyScale.z)
            : 1f;
        parentScale = Mathf.Max(parentScale, 0.0001f);

        float scaleFactor = Mathf.Min(1f, maxContainedWorldSize / largestWorldSize / parentScale);
        return currentLocalScale * scaleFactor;
    }

    private static float GetBottomOffsetForScale(Carriable item, Vector3 localScale)
    {
        Bounds localBounds = GetLocalBounds(item.gameObject);
        return Mathf.Max(0f, -localBounds.min.y * localScale.y);
    }

    private static Bounds GetLocalBounds(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(Vector3.zero, Vector3.one * 0.1f);

        bool hasBounds = false;
        var localBounds = new Bounds(Vector3.zero, Vector3.zero);
        foreach (var renderer in renderers)
        {
            var bounds = renderer.bounds;
            for (int x = 0; x <= 1; x++)
            {
                for (int y = 0; y <= 1; y++)
                {
                    for (int z = 0; z <= 1; z++)
                    {
                        var corner = new Vector3(
                            x == 0 ? bounds.min.x : bounds.max.x,
                            y == 0 ? bounds.min.y : bounds.max.y,
                            z == 0 ? bounds.min.z : bounds.max.z);
                        var localCorner = root.transform.InverseTransformPoint(corner);
                        if (!hasBounds)
                        {
                            localBounds = new Bounds(localCorner, Vector3.zero);
                            hasBounds = true;
                        }
                        else
                        {
                            localBounds.Encapsulate(localCorner);
                        }
                    }
                }
            }
        }

        return localBounds;
    }

    private static Bounds GetWorldBounds(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(root.transform.position, Vector3.one * 0.1f);

        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        return bounds;
    }
}
