using UnityEngine;
using UnityEngine.InputSystem;

public class ChessInteractionManager : MonoBehaviour
{
    private Renderer hoveredPiece;
    private Color pieceOriginalColor;
    
    private Renderer draggedPiece;
    private Collider draggedCollider;
    private float draggedOriginalY;
    private int dragStartX;
    private int dragStartZ;

    private Renderer hoveredSquare;
    private Color squareOriginalColor;

    public Color pieceHighlightColor = Color.yellow;
    public Color squareHighlightColor = new Color(0.2f, 0.8f, 1f);
    public float hoverFloatHeight = 0.5f;
    public float dragHeight = 1.5f;

    private Plane dragPlane;
    private StockfishClient stockfish;

    void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        stockfish = gameObject.GetComponent<StockfishClient>();
        if (stockfish == null)
        {
            stockfish = gameObject.AddComponent<StockfishClient>();
        }
        stockfish.StartEngine();
    }

    void Update()
    {
        if (!Cursor.visible)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        if (Camera.main == null || Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mousePos);
        bool isMousePressed = Mouse.current.leftButton.isPressed;
        bool isMouseJustPressed = Mouse.current.leftButton.wasPressedThisFrame;
        bool isMouseJustReleased = Mouse.current.leftButton.wasReleasedThisFrame;

        if (draggedPiece != null)
        {
            // --- DRAGGING LOGIC ---
            if (dragPlane.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                draggedPiece.transform.position = Vector3.Lerp(draggedPiece.transform.position, hitPoint, Time.deltaTime * 20f);
            }

            RaycastHit[] hits = Physics.RaycastAll(ray);
            Renderer foundSquare = null;
            foreach (var hit in hits)
            {
                if (hit.transform.parent != null && hit.transform.parent.name == "ChessBoard")
                {
                    foundSquare = hit.transform.GetComponent<Renderer>();
                    break;
                }
            }

            if (hoveredSquare != foundSquare)
            {
                ClearSquareHighlight();
                if (foundSquare != null)
                {
                    hoveredSquare = foundSquare;
                    squareOriginalColor = hoveredSquare.material.color;
                    hoveredSquare.material.color = squareHighlightColor;
                }
            }

            if (isMouseJustReleased)
            {
                DropPiece();
            }
        }
        else
        {
            // --- HOVER LOGIC ---
            RaycastHit hit;
            Renderer foundPiece = null;

            if (Physics.Raycast(ray, out hit))
            {
                if (hit.transform.parent != null && hit.transform.parent.name == "ChessPieces")
                {
                    foundPiece = hit.transform.GetComponent<Renderer>();
                }
            }

            if (hoveredPiece != foundPiece)
            {
                ClearPieceHighlight();
                if (foundPiece != null)
                {
                    hoveredPiece = foundPiece;
                    pieceOriginalColor = hoveredPiece.material.color;
                    hoveredPiece.material.color = pieceHighlightColor;

                    var anim = hoveredPiece.gameObject.GetComponent<ChessPieceHoverAnim>();
                    if (anim == null)
                    {
                        anim = hoveredPiece.gameObject.AddComponent<ChessPieceHoverAnim>();
                        anim.originalY = hoveredPiece.transform.position.y;
                    }
                    anim.targetY = anim.originalY + hoverFloatHeight;
                }
            }

            if (isMouseJustPressed && hoveredPiece != null)
            {
                GrabPiece(hoveredPiece);
            }
        }
    }

    void GrabPiece(Renderer piece)
    {
        dragStartX = Mathf.RoundToInt(piece.transform.position.x);
        dragStartZ = Mathf.RoundToInt(piece.transform.position.z);
        draggedPiece = piece;
        
        var anim = draggedPiece.GetComponent<ChessPieceHoverAnim>();
        if (anim != null)
        {
            draggedOriginalY = anim.originalY;
            Destroy(anim);
        }
        else
        {
            draggedOriginalY = draggedPiece.transform.position.y;
        }

        draggedCollider = draggedPiece.GetComponent<Collider>();
        if (draggedCollider != null) draggedCollider.enabled = false;

        dragPlane = new Plane(Vector3.up, new Vector3(0, draggedOriginalY + dragHeight, 0));
        hoveredPiece = null;
    }

    void DropPiece()
    {
        if (draggedPiece == null) return;

        if (draggedCollider != null) draggedCollider.enabled = true;

        Vector3 dropPos = draggedPiece.transform.position;
        dropPos.y = draggedOriginalY;

        if (hoveredSquare != null)
        {
            int targetX = Mathf.RoundToInt(hoveredSquare.transform.position.x);
            int targetZ = Mathf.RoundToInt(hoveredSquare.transform.position.z);
            
            if (targetX != dragStartX || targetZ != dragStartZ)
            {
                // Capture logic
                var piecesRoot = GameObject.Find("ChessPieces");
                if (piecesRoot != null)
                {
                    foreach (Transform p in piecesRoot.transform)
                    {
                        if (p == draggedPiece.transform) continue;
                        
                        int px = Mathf.RoundToInt(p.position.x);
                        int pz = Mathf.RoundToInt(p.position.z);
                        
                        if (px == targetX && pz == targetZ)
                        {
                            Destroy(p.gameObject);
                            break;
                        }
                    }
                }

                string move = GetNotation(dragStartX, dragStartZ) + GetNotation(targetX, targetZ);
                Debug.Log($"[Chess] Player moved: {move}");
                ProcessMove(move);
            }

            dropPos.x = targetX;
            dropPos.z = targetZ;
        }
        else 
        {
            dropPos.x = dragStartX;
            dropPos.z = dragStartZ;
        }

        var anim = draggedPiece.gameObject.AddComponent<ChessPieceHoverAnim>();
        anim.originalY = draggedOriginalY;
        anim.targetY = draggedOriginalY;
        
        draggedPiece.transform.position = new Vector3(dropPos.x, draggedPiece.transform.position.y, dropPos.z);
        draggedPiece.material.color = pieceOriginalColor;
        
        draggedPiece = null;
        draggedCollider = null;

        ClearSquareHighlight();
    }

    async void ProcessMove(string playerMove)
    {
        if (stockfish != null)
        {
            string bestMove = await stockfish.GetBestMoveAsync(playerMove);
            if (!string.IsNullOrEmpty(bestMove))
            {
                ExecuteOpponentMove(bestMove);
            }
        }
    }

    void ExecuteOpponentMove(string move)
    {
        Debug.Log($"[Chess] AI moved: {move}");
        if (ParseNotation(move, out int x1, out int z1, out int x2, out int z2))
        {
            Transform movedPiece = null;
            Transform capturedPiece = null;
            
            var piecesRoot = GameObject.Find("ChessPieces");
            if (piecesRoot != null)
            {
                foreach (Transform piece in piecesRoot.transform)
                {
                    int px = Mathf.RoundToInt(piece.position.x);
                    int pz = Mathf.RoundToInt(piece.position.z);
                    
                    if (px == x1 && pz == z1) movedPiece = piece;
                    if (px == x2 && pz == z2) capturedPiece = piece;
                }
            }

            if (capturedPiece != null)
            {
                Destroy(capturedPiece.gameObject);
            }

            if (movedPiece != null)
            {
                Vector3 target = movedPiece.position;
                target.x = x2;
                target.z = z2;
                
                var anim = movedPiece.gameObject.AddComponent<ChessPieceHoverAnim>();
                anim.originalY = target.y; 
                anim.targetY = target.y; 
                movedPiece.position = target;
            }
        }
    }

    string GetNotation(int x, int z)
    {
        return $"{(char)('a' + x)}{z + 1}";
    }
    
    bool ParseNotation(string notation, out int x1, out int z1, out int x2, out int z2)
    {
        if (notation.Length >= 4)
        {
            x1 = notation[0] - 'a';
            z1 = notation[1] - '1';
            x2 = notation[2] - 'a';
            z2 = notation[3] - '1';
            return true;
        }
        x1 = z1 = x2 = z2 = 0;
        return false;
    }

    void ClearPieceHighlight()
    {
        if (hoveredPiece != null)
        {
            hoveredPiece.material.color = pieceOriginalColor;
            
            var anim = hoveredPiece.GetComponent<ChessPieceHoverAnim>();
            if (anim != null)
            {
                anim.targetY = anim.originalY;
            }
            
            hoveredPiece = null;
        }
    }

    void ClearSquareHighlight()
    {
        if (hoveredSquare != null)
        {
            hoveredSquare.material.color = squareOriginalColor;
            hoveredSquare = null;
        }
    }
}
