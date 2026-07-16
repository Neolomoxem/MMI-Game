using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Replaces the chess scene's primitive geometry with the credited low-poly set
/// while preserving the root objects used by chess interaction and voice logic.
/// </summary>
public static class ChessPieceVisuals
{
    private const string ModelResourcePath = "Chess/ChessPiecesLowPolyFixed";
    private const string ModelResourceFolder = "Chess";
    private const string ModelAssetPath = "Assets/Resources/Chess/ChessPiecesLowPolyFixed.obj";
    private const string PieceResourceFolder = "Chess/Pieces";
    private const string PieceAssetFolder = "Assets/Resources/Chess/Pieces";
    private const float BoardSurfaceY = 0.1f;

    private static readonly Dictionary<string, float> TargetHeights = new(StringComparer.OrdinalIgnoreCase)
    {
        ["pawn"] = 0.83f,
        ["rook"] = 0.94f,
        ["knite"] = 1.09f,
        ["bishop"] = 1.15f,
        ["queen"] = 1.32f,
        ["king"] = 1.5f
    };

    public static bool ApplyToScene(Transform piecesRoot)
    {
        if (piecesRoot == null)
            return false;

        var meshes = BuildMeshLookup();
        if (meshes.Count == 0)
            return false;

        bool appliedAny = false;

        foreach (Transform piece in piecesRoot)
        {
            string meshKey = GetMeshKey(piece.name);
            if (meshKey == null || !meshes.TryGetValue(meshKey, out Mesh mesh))
            {
                Debug.LogWarning($"[ChessPieces] No low-poly mesh found for {piece.name}.");
                continue;
            }

            ApplyMesh(piece.gameObject, mesh, meshKey, piece.name.StartsWith("Black_", StringComparison.Ordinal));
            appliedAny = true;
        }

        return appliedAny;
    }

    private static Dictionary<string, Mesh> BuildMeshLookup()
    {
        var meshes = new Dictionary<string, Mesh>(StringComparer.OrdinalIgnoreCase);

        foreach (string key in TargetHeights.Keys)
        {
            Mesh mesh = LoadPieceMesh(key);
            if (mesh != null)
                meshes[key] = mesh;
        }

        if (meshes.Count > 0)
            return meshes;

#if UNITY_EDITOR
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ModelAssetPath))
        {
            if (asset is Mesh mesh)
                meshes[mesh.name] = mesh;
        }

        if (meshes.Count > 0)
            return meshes;
#endif

        foreach (var mesh in Resources.LoadAll<Mesh>(ModelResourceFolder))
            meshes[mesh.name] = mesh;

        var model = Resources.Load<GameObject>(ModelResourcePath);
        if (model == null)
        {
            Debug.LogWarning($"[ChessPieces] Could not load Resources/{ModelResourcePath}.");
            return meshes;
        }

        foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh != null)
            {
                meshes[filter.gameObject.name] = filter.sharedMesh;
                meshes[filter.sharedMesh.name] = filter.sharedMesh;
            }
        }

        return meshes;
    }

    private static Mesh LoadPieceMesh(string key)
    {
#if UNITY_EDITOR
        string assetPath = $"{PieceAssetFolder}/{key}.obj";
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (asset is Mesh mesh)
                return mesh;
        }
#endif

        var model = Resources.Load<GameObject>($"{PieceResourceFolder}/{key}");
        if (model == null)
            return null;

        var filter = model.GetComponentInChildren<MeshFilter>(true);
        return filter != null ? filter.sharedMesh : null;
    }

    private static void ApplyMesh(GameObject piece, Mesh mesh, string meshKey, bool isBlack)
    {
        var filter = piece.GetComponent<MeshFilter>();
        if (filter == null)
            filter = piece.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;

        if (piece.GetComponent<MeshRenderer>() == null)
            piece.AddComponent<MeshRenderer>();

        float meshHeight = Mathf.Max(0.001f, mesh.bounds.size.y);
        float uniformScale = TargetHeights[meshKey] / meshHeight;
        piece.transform.localScale = Vector3.one * uniformScale;

        Vector3 position = piece.transform.localPosition;
        position.y = BoardSurfaceY - mesh.bounds.min.y * uniformScale;
        piece.transform.localPosition = position;
        piece.transform.localRotation = isBlack
            ? Quaternion.Euler(0f, 180f, 0f)
            : Quaternion.identity;

        foreach (var oldCollider in piece.GetComponents<Collider>())
        {
            oldCollider.enabled = false;
            DestroyCollider(oldCollider);
        }

        var collider = piece.AddComponent<CapsuleCollider>();
        collider.direction = 1;
        collider.center = mesh.bounds.center;
        collider.height = mesh.bounds.size.y;
        collider.radius = Mathf.Min(
            collider.height * 0.5f,
            Mathf.Max(mesh.bounds.extents.x, mesh.bounds.extents.z));
    }

    private static void DestroyCollider(Collider collider)
    {
        if (Application.isPlaying)
            UnityEngine.Object.Destroy(collider);
        else
            UnityEngine.Object.DestroyImmediate(collider);
    }

    private static string GetMeshKey(string pieceName)
    {
        if (pieceName.IndexOf("Pawn", StringComparison.OrdinalIgnoreCase) >= 0) return "pawn";
        if (pieceName.IndexOf("Rook", StringComparison.OrdinalIgnoreCase) >= 0) return "rook";
        if (pieceName.IndexOf("Knight", StringComparison.OrdinalIgnoreCase) >= 0) return "knite";
        if (pieceName.IndexOf("Bishop", StringComparison.OrdinalIgnoreCase) >= 0) return "bishop";
        if (pieceName.IndexOf("Queen", StringComparison.OrdinalIgnoreCase) >= 0) return "queen";
        if (pieceName.IndexOf("King", StringComparison.OrdinalIgnoreCase) >= 0) return "king";
        return null;
    }
}
