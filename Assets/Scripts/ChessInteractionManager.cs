using UnityEngine;
using UnityEngine.InputSystem;
using ChessDotNet;

public class ChessInteractionManager : MonoBehaviour
{
    private ChessGame chessGame;
    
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
    
    private bool isPlayerTurn => chessGame.WhoseTurn == Player.White;
    private bool gameOver = false;

    void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        chessGame = new ChessGame();

        var uiGo = new GameObject("ChessUI");
        uiGo.AddComponent<ChessGameUI>();

        stockfish = gameObject.GetComponent<StockfishClient>();
        if (stockfish == null) stockfish = gameObject.AddComponent<StockfishClient>();
        stockfish.StartEngine();
        
        UpdateUI();
    }

    void Update()
    {
        if (!Cursor.visible)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        if (Camera.main == null || Mouse.current == null || gameOver) return;

        // InteractionMenu blocks interaction if open
        if (InteractionMenuController.Instance != null && InteractionMenuController.Instance.IsOpen)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                InteractionMenuController.Instance.SelectCurrent();
            }
            return;
        }

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mousePos);
        bool isMouseJustPressed = Mouse.current.leftButton.wasPressedThisFrame;
        bool isMouseJustReleased = Mouse.current.leftButton.wasReleasedThisFrame;

        if (draggedPiece != null)
        {
            // DRAGGING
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
        else if (isPlayerTurn)
        {
            // HOVER
            RaycastHit hit;
            Renderer foundPiece = null;

            if (Physics.Raycast(ray, out hit))
            {
                if (hit.transform.parent != null && hit.transform.parent.name == "ChessPieces")
                {
                    // Check if it belongs to white!
                    int px = Mathf.RoundToInt(hit.transform.position.x);
                    int pz = Mathf.RoundToInt(hit.transform.position.z);
                    var logicalPiece = chessGame.GetPieceAt(new Position(GetNotation(px, pz)));
                    if (logicalPiece != null && logicalPiece.Owner == Player.White)
                    {
                        foundPiece = hit.transform.GetComponent<Renderer>();
                    }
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

        if (hoveredSquare != null)
        {
            int targetX = Mathf.RoundToInt(hoveredSquare.transform.position.x);
            int targetZ = Mathf.RoundToInt(hoveredSquare.transform.position.z);
            
            if (targetX != dragStartX || targetZ != dragStartZ)
            {
                string startPos = GetNotation(dragStartX, dragStartZ);
                string endPos = GetNotation(targetX, targetZ);
                
                var logicalPiece = chessGame.GetPieceAt(new Position(startPos));
                
                // Promotion check
                if (logicalPiece != null && logicalPiece.GetFenCharacter() == 'P' && targetZ == 7)
                {
                    SnapVisually(targetX, targetZ); // Temporarily put it there
                    
                    var options = new RadialMenuOption[]
                    {
                        new RadialMenuOption { DisplayName = "Queen", OnSelect = () => FinalizePromotion(startPos, endPos, 'Q') },
                        new RadialMenuOption { DisplayName = "Rook", OnSelect = () => FinalizePromotion(startPos, endPos, 'R') },
                        new RadialMenuOption { DisplayName = "Bishop", OnSelect = () => FinalizePromotion(startPos, endPos, 'B') },
                        new RadialMenuOption { DisplayName = "Knight", OnSelect = () => FinalizePromotion(startPos, endPos, 'N') }
                    };
                    InteractionMenuController.Instance.OpenMenu(options);
                    ClearSquareHighlight();
                    draggedPiece = null;
                    return;
                }

                var move = new Move(startPos, endPos, Player.White);
                if (chessGame.IsValidMove(move))
                {
                    ExecuteMoveVisuallyAndLogically(move);
                    ClearSquareHighlight();
                    draggedPiece = null;
                    FireStockfish();
                    return;
                }
            }
        }
        
        // Invalid or cancelled drop
        SnapVisually(dragStartX, dragStartZ);
        ClearSquareHighlight();
        draggedPiece = null;
    }

    void SnapVisually(int x, int z)
    {
        Vector3 pos = draggedPiece.transform.position;
        pos.x = x;
        pos.z = z;
        pos.y = draggedOriginalY;
        
        draggedPiece.transform.position = pos;
        draggedPiece.material.color = pieceOriginalColor;
        
        var anim = draggedPiece.gameObject.AddComponent<ChessPieceHoverAnim>();
        anim.originalY = draggedOriginalY;
        anim.targetY = draggedOriginalY;
    }

    void FinalizePromotion(string startPos, string endPos, char promo)
    {
        var move = new Move(startPos, endPos, Player.White, promo);
        if (chessGame.IsValidMove(move))
        {
            ExecuteMoveVisuallyAndLogically(move);
            FireStockfish();
        }
        else
        {
            // Revert visually if invalid
            ParsePosition(startPos, out int sx, out int sz);
            MoveVisually(GetVisualPieceAt(Mathf.RoundToInt(endPos[0]-'a'), Mathf.RoundToInt(endPos[1]-'1')), sx, sz);
        }
    }

    void ExecuteMoveVisuallyAndLogically(Move move)
    {
        string start = move.OriginalPosition.ToString().ToLower();
        string end = move.NewPosition.ToString().ToLower();
        
        ParsePosition(start, out int sx, out int sz);
        ParsePosition(end, out int ex, out int ez);

        var pieceBefore = chessGame.GetPieceAt(move.OriginalPosition);

        chessGame.MakeMove(move, true);

        Transform movedPiece = draggedPiece != null ? draggedPiece.transform : GetVisualPieceAt(sx, sz);
        
        if (draggedPiece != null)
        {
            Vector3 pos = draggedPiece.transform.position;
            pos.x = ex;
            pos.z = ez;
            pos.y = draggedOriginalY;
            draggedPiece.transform.position = pos;
            draggedPiece.material.color = pieceOriginalColor;
            
            var anim = draggedPiece.gameObject.AddComponent<ChessPieceHoverAnim>();
            anim.originalY = draggedOriginalY;
            anim.targetY = draggedOriginalY;
        }
        else if (movedPiece != null)
        {
            MoveVisually(movedPiece, ex, ez);
        }

        // Handle Castling
        if (pieceBefore != null && char.ToLower(pieceBefore.GetFenCharacter()) == 'k')
        {
            if (start == "e1" && end == "g1") MoveVisually(GetVisualPieceAt(7, 0), 5, 0);
            if (start == "e1" && end == "c1") MoveVisually(GetVisualPieceAt(0, 0), 3, 0);
            if (start == "e8" && end == "g8") MoveVisually(GetVisualPieceAt(7, 7), 5, 7);
            if (start == "e8" && end == "c8") MoveVisually(GetVisualPieceAt(0, 7), 3, 7);
        }

        // Sync captures
        var piecesRoot = GameObject.Find("ChessPieces");
        if (piecesRoot != null)
        {
            foreach (Transform p in piecesRoot.transform)
            {
                int px = Mathf.RoundToInt(p.position.x);
                int pz = Mathf.RoundToInt(p.position.z);
                
                var logicalPiece = chessGame.GetPieceAt(new Position(GetNotation(px, pz)));
                if (logicalPiece == null)
                {
                    Destroy(p.gameObject);
                }
            }
        }
        
        UpdateUI();
    }

    async void FireStockfish()
    {
        if (gameOver) return;
        
        if (stockfish != null)
        {
            string fen = chessGame.GetFen();
            string bestMoveStr = await stockfish.GetBestMoveAsync(fen);
            if (!string.IsNullOrEmpty(bestMoveStr))
            {
                ParsePosition(bestMoveStr.Substring(0, 2), out int sx, out int sz);
                ParsePosition(bestMoveStr.Substring(2, 2), out int ex, out int ez);
                
                char promo = '\0';
                if (bestMoveStr.Length == 5) promo = char.ToUpper(bestMoveStr[4]);
                
                var move = new Move(bestMoveStr.Substring(0, 2), bestMoveStr.Substring(2, 2), Player.Black, promo != '\0' ? promo : default(char?));
                if (chessGame.IsValidMove(move))
                {
                    ExecuteMoveVisuallyAndLogically(move);
                }
            }
        }
    }

    void UpdateUI()
    {
        string status = "";
        string turn = chessGame.WhoseTurn == Player.White ? "White's Turn" : "Black's Turn";

        if (chessGame.IsCheckmated(chessGame.WhoseTurn))
        {
            status = "CHECKMATE!";
            gameOver = true;
        }
        else if (chessGame.IsStalemated(chessGame.WhoseTurn))
        {
            status = "STALEMATE!";
            gameOver = true;
        }
        else if (chessGame.IsInCheck(chessGame.WhoseTurn))
        {
            status = "CHECK!";
        }

        if (ChessGameUI.Instance != null)
        {
            ChessGameUI.Instance.UpdateState(turn, status);
        }
    }

    Transform GetVisualPieceAt(int x, int z)
    {
        var piecesRoot = GameObject.Find("ChessPieces");
        if (piecesRoot != null)
        {
            foreach (Transform p in piecesRoot.transform)
            {
                if (Mathf.RoundToInt(p.position.x) == x && Mathf.RoundToInt(p.position.z) == z)
                    return p;
            }
        }
        return null;
    }

    void MoveVisually(Transform piece, int tx, int tz)
    {
        if (piece == null) return;
        Vector3 pos = piece.position;
        pos.x = tx;
        pos.z = tz;
        piece.position = pos;
        
        var anim = piece.gameObject.GetComponent<ChessPieceHoverAnim>();
        if (anim == null) anim = piece.gameObject.AddComponent<ChessPieceHoverAnim>();
        anim.originalY = pos.y;
        anim.targetY = pos.y;
    }

    string GetNotation(int x, int z)
    {
        return $"{(char)('a' + x)}{z + 1}";
    }
    
    void ParsePosition(string pos, out int x, out int z)
    {
        x = pos[0] - 'a';
        z = pos[1] - '1';
    }

    void ClearPieceHighlight()
    {
        if (hoveredPiece != null)
        {
            hoveredPiece.material.color = pieceOriginalColor;
            var anim = hoveredPiece.GetComponent<ChessPieceHoverAnim>();
            if (anim != null) anim.targetY = anim.originalY;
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
