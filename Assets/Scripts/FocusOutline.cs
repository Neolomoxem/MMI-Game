using UnityEngine;

/// <summary>
/// Adds a glowing outline to a GameObject by creating a slightly larger
/// semi-transparent duplicate mesh. Enable/disable to toggle.
/// </summary>
public class FocusOutline : MonoBehaviour
{
    [SerializeField] private Color outlineColor = new Color(1f, 1f, 0.3f, 0.4f);
    [SerializeField] private float outlineScale = 1.12f;

    private GameObject _outlineChild;
    private Material _outlineMat;

    public void SetColor(Color color)
    {
        outlineColor = color;
        if (_outlineMat != null)
            _outlineMat.color = color;
    }

    private void OnEnable()
    {
        CreateOutline();
    }

    private void OnDisable()
    {
        DestroyOutline();
    }

    private void CreateOutline()
    {
        if (_outlineChild != null) DestroyOutline();

        var meshFilters = GetComponentsInChildren<MeshFilter>();
        if (meshFilters.Length == 0) return;

        _outlineChild = new GameObject("FocusOutline");
        _outlineChild.transform.SetParent(transform);
        _outlineChild.transform.localPosition = Vector3.zero;
        _outlineChild.transform.localRotation = Quaternion.identity;
        _outlineChild.transform.localScale = Vector3.one;

        // Create a simple unlit transparent material
        var mat = new Material(Shader.Find("Unlit/Color"));
        mat.color = outlineColor;
        mat.renderQueue = 3000;
        _outlineMat = mat;

        foreach (var mf in meshFilters)
        {
            if (mf == null || mf.sharedMesh == null || mf.transform.IsChildOf(_outlineChild.transform))
                continue;

            var outlinePart = new GameObject(mf.gameObject.name + "_Outline");
            
            // Parent to the target mesh to inherit perfectly
            outlinePart.transform.SetParent(mf.transform, false);
            outlinePart.transform.localPosition = Vector3.zero;
            outlinePart.transform.localRotation = Quaternion.identity;
            outlinePart.transform.localScale = Vector3.one * outlineScale;
            
            // Re-parent to _outlineChild while keeping world placement
            outlinePart.transform.SetParent(_outlineChild.transform, true);

            var outlineMf = outlinePart.AddComponent<MeshFilter>();
            outlineMf.sharedMesh = mf.sharedMesh;

            var outlineMr = outlinePart.AddComponent<MeshRenderer>();
            
            var originalMr = mf.GetComponent<MeshRenderer>();
            if (originalMr != null && originalMr.sharedMaterials != null)
            {
                var mats = new Material[originalMr.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = mat;
                outlineMr.sharedMaterials = mats;
            }
            else
            {
                outlineMr.sharedMaterial = mat;
            }
        }
    }

    private void DestroyOutline()
    {
        if (_outlineChild != null)
        {
            if (Application.isPlaying)
                Destroy(_outlineChild);
            else
                DestroyImmediate(_outlineChild);
            _outlineChild = null;
        }
    }
}
