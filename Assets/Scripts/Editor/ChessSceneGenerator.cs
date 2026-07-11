using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class ChessSceneGenerator : MonoBehaviour
{
    [MenuItem("Tools/Generate Chess Scene")]
    public static void Generate()
    {
        // 1. Cleanup Scene
        var objectsToKeep = new HashSet<string> {
            "Directional Light", "Global Volume"
        };

        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();

        foreach (var go in roots)
        {
            if (!objectsToKeep.Contains(go.name) && go.name != "ChessEnvironment")
            {
                DestroyImmediate(go);
            }
        }

        var oldEnv = GameObject.Find("ChessEnvironment");
        if (oldEnv != null) DestroyImmediate(oldEnv);

        // 2. Setup Container
        var env = new GameObject("ChessEnvironment");

        // 3. Setup Static Camera
        var cameraGo = new GameObject("MainCamera");
        cameraGo.transform.parent = env.transform;
        cameraGo.transform.position = new Vector3(3.5f, 8f, -4f); // Angled view of the board
        cameraGo.transform.rotation = Quaternion.Euler(60f, 0f, 0f);
        var cam = cameraGo.AddComponent<Camera>();
        cameraGo.AddComponent<AudioListener>();
        cameraGo.tag = "MainCamera";
        cameraGo.AddComponent<ChessInteractionManager>();

        // 4. Generate Chess Board
        var board = new GameObject("ChessBoard");
        board.transform.parent = env.transform;

        var darkMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        darkMat.color = new Color(0.2f, 0.2f, 0.2f);
        
        var lightMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        lightMat.color = new Color(0.8f, 0.8f, 0.8f);

        for (int x = 0; x < 8; x++)
        {
            for (int z = 0; z < 8; z++)
            {
                var square = GameObject.CreatePrimitive(PrimitiveType.Cube);
                square.name = $"Square_{x}_{z}";
                square.transform.parent = board.transform;
                square.transform.position = new Vector3(x, 0, z);
                square.transform.localScale = new Vector3(1, 0.2f, 1);
                
                bool isLight = (x + z) % 2 != 0;
                square.GetComponent<MeshRenderer>().material = isLight ? lightMat : darkMat;

                // Faint Notation Label
                var textGo = new GameObject("Notation");
                textGo.transform.parent = board.transform;
                textGo.transform.position = new Vector3(x - 0.35f, 0.102f, z - 0.35f);
                textGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                
                var tm = textGo.AddComponent<TextMesh>();
                tm.text = $"{(char)('a' + x)}{z + 1}";
                tm.fontSize = 32;
                tm.characterSize = 0.05f;
                tm.color = isLight ? new Color(0.2f, 0.2f, 0.2f, 0.4f) : new Color(0.8f, 0.8f, 0.8f, 0.4f);
                tm.anchor = TextAnchor.MiddleCenter;
            }
        }

        // 5. Spawn Placeholder Pieces
        var piecesRoot = new GameObject("ChessPieces");
        piecesRoot.transform.parent = env.transform;

        var whiteMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        whiteMat.color = Color.white;
        
        var blackMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        blackMat.color = new Color(0.2f, 0.2f, 0.2f);

        // Function to create a piece
        void CreatePiece(string name, int x, int z, PrimitiveType type, Material mat, float scaleY = 1f)
        {
            var piece = GameObject.CreatePrimitive(type);
            piece.name = name;
            piece.transform.parent = piecesRoot.transform;
            piece.transform.position = new Vector3(x, 0.1f + (scaleY / 2f), z);
            piece.transform.localScale = new Vector3(0.6f, scaleY, 0.6f);
            piece.GetComponent<MeshRenderer>().material = mat;
        }

        // Spawn Pawns
        for (int x = 0; x < 8; x++)
        {
            CreatePiece($"White_Pawn_{x}", x, 1, PrimitiveType.Cylinder, whiteMat, 0.6f);
            CreatePiece($"Black_Pawn_{x}", x, 6, PrimitiveType.Cylinder, blackMat, 0.6f);
        }

        // Spawn other placeholder pieces (just simple cubes for now to indicate positions)
        int[] backRanks = new int[] { 0, 7 };
        Material[] mats = new Material[] { whiteMat, blackMat };
        string[] colors = new string[] { "White", "Black" };

        for (int i = 0; i < 2; i++)
        {
            int z = backRanks[i];
            Material mat = mats[i];
            string c = colors[i];

            CreatePiece($"{c}_Rook_0", 0, z, PrimitiveType.Cube, mat, 0.8f);
            CreatePiece($"{c}_Rook_1", 7, z, PrimitiveType.Cube, mat, 0.8f);

            CreatePiece($"{c}_Knight_0", 1, z, PrimitiveType.Capsule, mat, 0.8f);
            CreatePiece($"{c}_Knight_1", 6, z, PrimitiveType.Capsule, mat, 0.8f);

            CreatePiece($"{c}_Bishop_0", 2, z, PrimitiveType.Cylinder, mat, 1.0f);
            CreatePiece($"{c}_Bishop_1", 5, z, PrimitiveType.Cylinder, mat, 1.0f);

            CreatePiece($"{c}_Queen", 3, z, PrimitiveType.Sphere, mat, 0.8f);
            CreatePiece($"{c}_King", 4, z, PrimitiveType.Cube, mat, 1.2f);
        }

        Debug.Log("Chess Scene generated successfully.");
    }
}
