using UnityEngine;
using UnityEngine.InputSystem;
using ChessDotNet;
using System.Collections.Generic;
using System.Text.RegularExpressions;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class ChessInteractionManager : MonoBehaviour
{
    private enum ChessGameAction
    {
        None,
        NewGame,
        Restart,
        Resign,
        OfferDraw,
        Exit
    }

    private sealed class PieceSnapshot
    {
        public GameObject Template;
        public string Name;
        public Vector3 LocalPosition;
        public Quaternion LocalRotation;
        public Vector3 LocalScale;
    }

    private sealed class VoiceMoveCandidate
    {
        public Renderer Renderer;
        public int TargetX;
        public int TargetZ;
    }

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
    public float moveAnimationDuration = 0.35f;
    public float moveAnimationLiftHeight = 0.35f;
    public Key gameMenuKey = Key.Escape;
    public Key alternateGameMenuKey = Key.M;

    private Plane dragPlane;
    private StockfishClient stockfish;
    private VoiceCommandParser voiceParser;
    private readonly List<PieceSnapshot> startingPieceSnapshots = new();
    private GameObject pieceTemplateRoot;
    private string lastVoiceRaw = "-";
    private string lastVoiceScheme = "-";
    private string lastVoiceMove = "-";
    private string lastVoiceResult = "waiting for command";
    private bool lastVoiceSucceeded;
    private string statusOverride = "";
    private int gameRevision = 0;
    
    private bool isPlayerTurn => chessGame.WhoseTurn == Player.White;
    private bool gameOver = false;

    void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        chessGame = new ChessGame();
        EnsureInteractionMenuController();
        InitializeBoardPositions();
        CacheStartingPieces();

        var uiGo = new GameObject("ChessUI");
        uiGo.AddComponent<ChessGameUI>();

        stockfish = gameObject.GetComponent<StockfishClient>();
        if (stockfish == null) stockfish = gameObject.AddComponent<StockfishClient>();
        stockfish.StartEngine();

        voiceParser = FindAnyObjectByType<VoiceCommandParser>();
        if (voiceParser != null)
        {
            voiceParser.OnCommandParsed += OnVoiceCommandParsed;
            voiceParser.OnNoMatch += OnVoiceCommandNoMatch;
        }
        
        UpdateUI();
        PushVoiceHoverDebug();
        PushVoiceCommandDebug();
    }

    void OnDestroy()
    {
        if (voiceParser != null)
        {
            voiceParser.OnCommandParsed -= OnVoiceCommandParsed;
            voiceParser.OnNoMatch -= OnVoiceCommandNoMatch;
        }
    }

    void Update()
    {
        if (!Cursor.visible)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        if (chessGame == null) return;

        if (HandleGameMenuInput())
            return;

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
                    GetPieceBoardCoordinates(hit.transform, out int px, out int pz);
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

                PushVoiceHoverDebug();
            }

            if (isMouseJustPressed && hoveredPiece != null)
            {
                GrabPiece(hoveredPiece);
            }
        }
    }

    void GrabPiece(Renderer piece)
    {
        GetPieceBoardCoordinates(piece.transform, out dragStartX, out dragStartZ);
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

        var moveAnim = draggedPiece.GetComponent<ChessPieceMoveAnim>();
        if (moveAnim != null)
            Destroy(moveAnim);

        draggedCollider = draggedPiece.GetComponent<Collider>();
        if (draggedCollider != null) draggedCollider.enabled = false;

        dragPlane = new Plane(Vector3.up, new Vector3(0, draggedOriginalY + dragHeight, 0));
        hoveredPiece = null;
        PushVoiceHoverDebug();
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

    private void OnVoiceCommandParsed(VoiceCommandParser.ParseResult result)
    {
        if (TryHandleGameActionCommand(result.rawText, result.IsStatic ? result.staticCommand : null))
            return;

        if (!result.IsChessMove)
            return;

        TryMovePieceByVoice(result);
    }

    private void OnVoiceCommandNoMatch(string rawText, int score)
    {
        if (TryHandleGameActionCommand(rawText))
            return;

        if (VoiceCommandParser.TryParseChessMove(rawText, out var result))
            TryMovePieceByVoice(result);
    }

    private bool TryMovePieceByVoice(VoiceCommandParser.ParseResult result)
    {
        string rawText = result.rawText;

        if (TryHandleGameActionCommand(rawText))
            return true;

        if (!result.IsChessMove)
        {
            ReportVoiceCommand(rawText, "-", "-", "not a chess move command", false);
            return false;
        }

        if (chessGame == null || gameOver || !isPlayerTurn)
        {
            ReportVoiceCommand(rawText, "-", "-", "ignored: not the player's turn", false);
            return false;
        }

        if (InteractionMenuController.Instance != null && InteractionMenuController.Instance.IsOpen)
        {
            ReportVoiceCommand(rawText, "-", "-", "ignored: menu is open", false);
            return false;
        }

        if (draggedPiece != null)
        {
            ReportVoiceCommand(rawText, "-", "-", "ignored: piece is being dragged", false);
            return false;
        }

        if (result.isCastle)
        {
            result.sourceSquare = "e1";
            result.targetSquare = result.castleSide == "queen" ? "c1" : "g1";
            result.pieceName = "king";
        }

        bool hasTarget = TryParseVoiceSquare(result.targetSquare, out int targetX, out int targetZ);
        Renderer selectedPiece;
        string resolveFailure;

        if (!hasTarget && result.hasRelativeTarget && !result.HasSourceSquare && !result.usesHoveredPiece)
        {
            selectedPiece = ResolveRelativeVoiceSelectedPiece(result, out targetX, out targetZ, out resolveFailure);
            hasTarget = selectedPiece != null;
        }
        else
        {
            selectedPiece = ResolveVoiceSelectedPiece(result, hasTarget, targetX, targetZ, out resolveFailure);
        }

        if (selectedPiece == null)
        {
            ReportVoiceCommand(rawText, DescribeVoiceScheme(result), "-", resolveFailure, false);
            return false;
        }

        GetPieceBoardCoordinates(selectedPiece.transform, out int startX, out int startZ);
        string startPos = GetNotation(startX, startZ);
        var logicalPiece = chessGame.GetPieceAt(new Position(startPos));
        if (logicalPiece == null || logicalPiece.Owner != Player.White)
        {
            ReportVoiceCommand(rawText, DescribeVoiceScheme(result), startPos, "selected piece is not a movable white piece", false);
            return false;
        }

        if (result.HasPieceHint && !MatchesVoicePieceHint(logicalPiece.GetFenCharacter(), result.pieceName))
        {
            ReportVoiceCommand(rawText, DescribeVoiceScheme(result), startPos, $"selected piece is not a {result.pieceName}", false);
            return false;
        }

        if (!hasTarget && result.hasRelativeTarget)
        {
            targetX = startX + result.relativeFileOffset;
            targetZ = startZ + result.relativeRankOffset;
            hasTarget = true;
        }

        if (!hasTarget)
        {
            ReportVoiceCommand(rawText, DescribeVoiceScheme(result), $"{startPos} -> ?", "could not understand destination", false);
            return false;
        }

        string targetLabel = IsBoardCoordinate(targetX, targetZ) ? GetNotation(targetX, targetZ) : $"{targetX},{targetZ}";
        string moveLabel = $"{startPos} -> {targetLabel}";

        if (!IsBoardCoordinate(targetX, targetZ))
        {
            ReportVoiceCommand(rawText, DescribeVoiceScheme(result), moveLabel, "target is off the board", false);
            return false;
        }

        if (targetX == startX && targetZ == startZ)
        {
            ReportVoiceCommand(rawText, DescribeVoiceScheme(result), moveLabel, "target square is the current square", false);
            return false;
        }

        string endPos = GetNotation(targetX, targetZ);
        var move = new Move(startPos, endPos, Player.White);
        if (!chessGame.IsValidMove(move))
        {
            ReportVoiceCommand(rawText, DescribeVoiceScheme(result), moveLabel, "invalid chess move", false);
            return false;
        }

        PreparePieceForVoiceMove(selectedPiece);
        ExecuteMoveVisuallyAndLogically(move);
        FireStockfish();
        ReportVoiceCommand(rawText, DescribeVoiceScheme(result), moveLabel, $"moved {GetPieceDebugLabel(selectedPiece)}", true);
        return true;
    }

    private Renderer ResolveVoiceSelectedPiece(VoiceCommandParser.ParseResult result, bool hasTarget, int targetX, int targetZ, out string failure)
    {
        failure = "";

        if (result.HasSourceSquare)
        {
            if (!TryParseVoiceSquare(result.sourceSquare, out int sourceX, out int sourceZ))
            {
                failure = "could not understand source square";
                return null;
            }

            var sourceVisual = GetVisualPieceAt(sourceX, sourceZ);
            if (sourceVisual == null)
            {
                failure = $"no piece at {result.sourceSquare}";
                return null;
            }

            return sourceVisual.GetComponent<Renderer>();
        }

        if (result.usesHoveredPiece)
        {
            if (hoveredPiece == null)
            {
                failure = "no hovered white piece for 'this'";
                return null;
            }

            return hoveredPiece;
        }

        if (hasTarget)
        {
            var candidates = FindLegalVoiceMoveCandidates(result, targetX, targetZ);
            if (candidates.Count == 1)
                return candidates[0];

            if (candidates.Count > 1)
            {
                var hoveredCandidate = ResolveHoveredCandidate(candidates);
                if (hoveredCandidate != null)
                    return hoveredCandidate;

                failure = $"ambiguous target piece: {DescribeCandidates(candidates)}";
                return null;
            }

            failure = result.HasPieceHint
                ? $"no legal {result.pieceName} move to {GetNotation(targetX, targetZ)}"
                : $"no legal white move to {GetNotation(targetX, targetZ)}";
            return null;
        }

        if (hoveredPiece != null)
            return hoveredPiece;

        failure = "could not resolve target piece";
        return null;
    }

    private Renderer ResolveRelativeVoiceSelectedPiece(VoiceCommandParser.ParseResult result, out int targetX, out int targetZ, out string failure)
    {
        targetX = 0;
        targetZ = 0;
        failure = "";

        var candidates = FindLegalRelativeVoiceMoveCandidates(result);
        if (candidates.Count == 1)
        {
            targetX = candidates[0].TargetX;
            targetZ = candidates[0].TargetZ;
            return candidates[0].Renderer;
        }

        if (candidates.Count > 1)
        {
            var hoveredCandidate = ResolveHoveredCandidate(candidates);
            if (hoveredCandidate != null)
            {
                targetX = hoveredCandidate.TargetX;
                targetZ = hoveredCandidate.TargetZ;
                return hoveredCandidate.Renderer;
            }

            failure = $"ambiguous relative move: {DescribeCandidates(candidates)}";
            return null;
        }

        string pieceLabel = result.HasPieceHint ? result.pieceName : "white piece";
        failure = $"no legal {pieceLabel} relative move {FormatRelativeOffset(result)}";
        return null;
    }

    private List<VoiceMoveCandidate> FindLegalRelativeVoiceMoveCandidates(VoiceCommandParser.ParseResult result)
    {
        var candidates = new List<VoiceMoveCandidate>();
        if (chessGame == null)
            return candidates;

        var piecesRoot = GameObject.Find("ChessPieces");
        if (piecesRoot == null)
            return candidates;

        foreach (Transform pieceTransform in piecesRoot.transform)
        {
            GetPieceBoardCoordinates(pieceTransform, out int sourceX, out int sourceZ);
            if (!IsBoardCoordinate(sourceX, sourceZ))
                continue;

            int targetX = sourceX + result.relativeFileOffset;
            int targetZ = sourceZ + result.relativeRankOffset;
            if (!IsBoardCoordinate(targetX, targetZ) || (sourceX == targetX && sourceZ == targetZ))
                continue;

            string sourceSquare = GetNotation(sourceX, sourceZ);
            var logicalPiece = chessGame.GetPieceAt(new Position(sourceSquare));
            if (logicalPiece == null || logicalPiece.Owner != Player.White)
                continue;

            if (result.HasPieceHint && !MatchesVoicePieceHint(logicalPiece.GetFenCharacter(), result.pieceName))
                continue;

            string targetSquare = GetNotation(targetX, targetZ);
            var move = new Move(sourceSquare, targetSquare, Player.White);
            if (!chessGame.IsValidMove(move))
                continue;

            var renderer = pieceTransform.GetComponent<Renderer>();
            if (renderer != null)
            {
                candidates.Add(new VoiceMoveCandidate
                {
                    Renderer = renderer,
                    TargetX = targetX,
                    TargetZ = targetZ
                });
            }
        }

        return candidates;
    }

    private List<Renderer> FindLegalVoiceMoveCandidates(VoiceCommandParser.ParseResult result, int targetX, int targetZ)
    {
        var candidates = new List<Renderer>();
        if (chessGame == null || !IsBoardCoordinate(targetX, targetZ))
            return candidates;

        var piecesRoot = GameObject.Find("ChessPieces");
        if (piecesRoot == null)
            return candidates;

        foreach (Transform pieceTransform in piecesRoot.transform)
        {
            GetPieceBoardCoordinates(pieceTransform, out int sourceX, out int sourceZ);
            if (!IsBoardCoordinate(sourceX, sourceZ) || (sourceX == targetX && sourceZ == targetZ))
                continue;

            string sourceSquare = GetNotation(sourceX, sourceZ);
            var logicalPiece = chessGame.GetPieceAt(new Position(sourceSquare));
            if (logicalPiece == null || logicalPiece.Owner != Player.White)
                continue;

            if (result.HasPieceHint && !MatchesVoicePieceHint(logicalPiece.GetFenCharacter(), result.pieceName))
                continue;

            string targetSquare = GetNotation(targetX, targetZ);
            var move = new Move(sourceSquare, targetSquare, Player.White);
            if (!chessGame.IsValidMove(move))
                continue;

            var renderer = pieceTransform.GetComponent<Renderer>();
            if (renderer != null)
                candidates.Add(renderer);
        }

        return candidates;
    }

    private Renderer ResolveHoveredCandidate(List<Renderer> candidates)
    {
        if (hoveredPiece == null || candidates == null)
            return null;

        foreach (var candidate in candidates)
        {
            if (candidate == hoveredPiece)
                return candidate;
        }

        return null;
    }

    private VoiceMoveCandidate ResolveHoveredCandidate(List<VoiceMoveCandidate> candidates)
    {
        if (hoveredPiece == null || candidates == null)
            return null;

        foreach (var candidate in candidates)
        {
            if (candidate.Renderer == hoveredPiece)
                return candidate;
        }

        return null;
    }

    private bool MatchesVoicePieceHint(char fenCharacter, string pieceName)
    {
        if (string.IsNullOrWhiteSpace(pieceName))
            return true;

        char expected = PieceNameToFen(pieceName);
        return expected != '\0' && char.ToUpperInvariant(fenCharacter) == expected;
    }

    private static char PieceNameToFen(string pieceName)
    {
        switch (pieceName)
        {
            case "pawn":
                return 'P';
            case "knight":
                return 'N';
            case "bishop":
                return 'B';
            case "rook":
                return 'R';
            case "queen":
                return 'Q';
            case "king":
                return 'K';
            default:
                return '\0';
        }
    }

    private string DescribeCandidates(List<Renderer> candidates)
    {
        if (candidates == null || candidates.Count == 0)
            return "-";

        var labels = new List<string>();
        foreach (var candidate in candidates)
            labels.Add(GetPieceDebugLabel(candidate));

        return string.Join(", ", labels);
    }

    private string DescribeCandidates(List<VoiceMoveCandidate> candidates)
    {
        if (candidates == null || candidates.Count == 0)
            return "-";

        var labels = new List<string>();
        foreach (var candidate in candidates)
        {
            string target = IsBoardCoordinate(candidate.TargetX, candidate.TargetZ)
                ? GetNotation(candidate.TargetX, candidate.TargetZ)
                : $"{candidate.TargetX},{candidate.TargetZ}";
            labels.Add($"{GetPieceDebugLabel(candidate.Renderer)} -> {target}");
        }

        return string.Join(", ", labels);
    }

    private static string FormatRelativeOffset(VoiceCommandParser.ParseResult result)
    {
        return $"{result.relativeFileOffset:+#;-#;0},{result.relativeRankOffset:+#;-#;0}";
    }

    private string DescribeVoiceScheme(VoiceCommandParser.ParseResult result)
    {
        if (result.isCastle)
            return "castle";

        if (result.HasSourceSquare && result.HasTargetSquare)
            return "source square";

        if (result.HasPieceHint && result.HasTargetSquare)
            return "piece to square";

        if (result.usesHoveredPiece)
            return "hovered piece";

        if (result.HasTargetSquare)
            return "legal target";

        if (result.hasRelativeTarget)
            return "relative offset";

        return "chess move";
    }

    private static bool TryParseVoiceSquare(string square, out int x, out int z)
    {
        x = 0;
        z = 0;

        if (string.IsNullOrWhiteSpace(square) || square.Length != 2)
            return false;

        char file = char.ToLowerInvariant(square[0]);
        char rank = square[1];
        if (file < 'a' || file > 'h' || rank < '1' || rank > '8')
            return false;

        x = file - 'a';
        z = rank - '1';
        return true;
    }

    private void PreparePieceForVoiceMove(Renderer selectedPiece)
    {
        if (selectedPiece == null)
            return;

        if (hoveredPiece == selectedPiece)
        {
            selectedPiece.material.color = pieceOriginalColor;
            hoveredPiece = null;
        }

        var anim = selectedPiece.GetComponent<ChessPieceHoverAnim>();
        if (anim != null)
        {
            Vector3 pos = selectedPiece.transform.position;
            pos.y = anim.originalY;
            selectedPiece.transform.position = pos;
            Destroy(anim);
        }

        var moveAnim = selectedPiece.GetComponent<ChessPieceMoveAnim>();
        if (moveAnim != null)
            Destroy(moveAnim);
    }

    private bool HandleGameMenuInput()
    {
        bool menuKeyPressed = WasMenuKeyPressed();
        var menu = InteractionMenuController.Instance;

        if (menu != null && menu.IsOpen)
        {
            if (menuKeyPressed)
            {
                menu.CloseMenu();
                return true;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                menu.SelectCurrent();

            return true;
        }

        if (menuKeyPressed)
        {
            OpenGameActionMenu();
            return true;
        }

        return false;
    }

    private bool WasMenuKeyPressed()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return false;

        bool primaryPressed = gameMenuKey != Key.None && keyboard[gameMenuKey].wasPressedThisFrame;
        bool alternatePressed = alternateGameMenuKey != Key.None && keyboard[alternateGameMenuKey].wasPressedThisFrame;
        return primaryPressed || alternatePressed;
    }

    private void OpenGameActionMenu()
    {
        EnsureInteractionMenuController();
        if (InteractionMenuController.Instance == null)
            return;

        var options = new RadialMenuOption[]
        {
            new RadialMenuOption("New game", null, StartNewGame),
            new RadialMenuOption("Restart", null, RestartGame),
            new RadialMenuOption("Resign", null, ResignGame),
            new RadialMenuOption("Offer draw", null, OfferDraw),
            new RadialMenuOption("Exit", null, ExitGame)
        };

        InteractionMenuController.Instance.OpenMenu(options);
    }

    private void EnsureInteractionMenuController()
    {
        if (InteractionMenuController.Instance != null)
            return;

        var go = new GameObject("InteractionMenuManager");
        go.AddComponent<InteractionMenuController>();
    }

    private bool TryHandleGameActionCommand(string rawText, string staticCommand = null)
    {
        if (!TryResolveGameAction(rawText, staticCommand, out ChessGameAction action))
            return false;

        PerformGameAction(action, rawText);
        return true;
    }

    private bool TryResolveGameAction(string rawText, string staticCommand, out ChessGameAction action)
    {
        action = ChessGameAction.None;

        switch (staticCommand)
        {
            case "new_game":
                action = ChessGameAction.NewGame;
                return true;
            case "restart":
                action = ChessGameAction.Restart;
                return true;
            case "resign":
                action = ChessGameAction.Resign;
                return true;
            case "offer_draw":
                action = ChessGameAction.OfferDraw;
                return true;
            case "exit":
                action = ChessGameAction.Exit;
                return true;
        }

        if (string.IsNullOrWhiteSpace(rawText))
            return false;

        string normalized = Normalize(rawText);

        if (Regex.IsMatch(normalized, @"\bnew\s+game\b", RegexOptions.IgnoreCase)
            || Regex.IsMatch(normalized, @"\bstart\s+(a\s+)?new\s+game\b", RegexOptions.IgnoreCase))
        {
            action = ChessGameAction.NewGame;
            return true;
        }

        if (ContainsWord(normalized, "restart"))
        {
            action = ChessGameAction.Restart;
            return true;
        }

        if (ContainsWord(normalized, "resign"))
        {
            action = ChessGameAction.Resign;
            return true;
        }

        if (Regex.IsMatch(normalized, @"\boffer\s+(a\s+)?draw\b", RegexOptions.IgnoreCase)
            || Regex.IsMatch(normalized, @"\bdraw\s+offer\b", RegexOptions.IgnoreCase))
        {
            action = ChessGameAction.OfferDraw;
            return true;
        }

        if (ContainsWord(normalized, "exit") || ContainsWord(normalized, "quit"))
        {
            action = ChessGameAction.Exit;
            return true;
        }

        return false;
    }

    private void PerformGameAction(ChessGameAction action, string rawText)
    {
        switch (action)
        {
            case ChessGameAction.NewGame:
                ResetGame(CleanActionRaw(rawText, "New game"), "new game started");
                break;
            case ChessGameAction.Restart:
                ResetGame(CleanActionRaw(rawText, "Restart"), "game restarted");
                break;
            case ChessGameAction.Resign:
                ResignGame(CleanActionRaw(rawText, "Resign"));
                break;
            case ChessGameAction.OfferDraw:
                OfferDraw(CleanActionRaw(rawText, "Offer draw"));
                break;
            case ChessGameAction.Exit:
                ExitGame(CleanActionRaw(rawText, "Exit"));
                break;
        }
    }

    private static string CleanActionRaw(string rawText, string fallback)
    {
        return string.IsNullOrWhiteSpace(rawText) ? fallback : rawText;
    }

    private void StartNewGame()
    {
        ResetGame("New game", "new game started");
    }

    private void RestartGame()
    {
        ResetGame("Restart", "game restarted");
    }

    private void ResignGame()
    {
        ResignGame("Resign");
    }

    private void OfferDraw()
    {
        OfferDraw("Offer draw");
    }

    private void ExitGame()
    {
        ExitGame("Exit");
    }

    private void ResetGame(string rawText, string result)
    {
        gameRevision++;
        chessGame = new ChessGame();
        gameOver = false;
        statusOverride = "";

        ClearInteractionState();
        RestoreStartingPieces();
        UpdateUI();
        PushVoiceHoverDebug();
        ReportVoiceCommand(rawText, "game action", "-", result, true);
    }

    private void ResignGame(string rawText)
    {
        if (gameOver)
        {
            ReportVoiceCommand(rawText, "game action", "-", "ignored: game is already over", false);
            return;
        }

        gameRevision++;
        gameOver = true;
        statusOverride = "WHITE RESIGNED";
        ClearInteractionState();
        UpdateUI();
        ReportVoiceCommand(rawText, "game action", "-", "white resigned", true);
    }

    private void OfferDraw(string rawText)
    {
        if (gameOver)
        {
            ReportVoiceCommand(rawText, "game action", "-", "ignored: game is already over", false);
            return;
        }

        statusOverride = "DRAW OFFERED";
        UpdateUI();
        ReportVoiceCommand(rawText, "game action", "-", "draw offered", true);
    }

    private void ExitGame(string rawText)
    {
        gameRevision++;
        ReportVoiceCommand(rawText, "game action", "-", "exit requested", true);

#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ClearInteractionState()
    {
        if (draggedCollider != null)
            draggedCollider.enabled = true;

        ClearPieceHighlight();
        ClearSquareHighlight();

        draggedPiece = null;
        draggedCollider = null;
        hoveredPiece = null;
        hoveredSquare = null;
    }

    private void CacheStartingPieces()
    {
        if (startingPieceSnapshots.Count > 0)
            return;

        var piecesRoot = GameObject.Find("ChessPieces");
        if (piecesRoot == null)
        {
            Debug.LogWarning("[ChessGame] Could not cache starting pieces because ChessPieces was not found.");
            return;
        }

        pieceTemplateRoot = new GameObject("ChessPieceTemplateCache");
        pieceTemplateRoot.transform.SetParent(transform, false);
        pieceTemplateRoot.SetActive(false);

        foreach (Transform piece in piecesRoot.transform)
        {
            var template = Instantiate(piece.gameObject, pieceTemplateRoot.transform);
            template.name = piece.name;

            startingPieceSnapshots.Add(new PieceSnapshot
            {
                Template = template,
                Name = piece.name,
                LocalPosition = piece.localPosition,
                LocalRotation = piece.localRotation,
                LocalScale = piece.localScale
            });
        }
    }

    private void RestoreStartingPieces()
    {
        var piecesRoot = GameObject.Find("ChessPieces");
        if (piecesRoot == null)
        {
            Debug.LogWarning("[ChessGame] Could not restore pieces because ChessPieces was not found.");
            return;
        }

        if (startingPieceSnapshots.Count == 0)
            CacheStartingPieces();

        for (int i = piecesRoot.transform.childCount - 1; i >= 0; i--)
        {
            var child = piecesRoot.transform.GetChild(i).gameObject;
            if (Application.isPlaying)
                Destroy(child);
            else
                DestroyImmediate(child);
        }

        foreach (var snapshot in startingPieceSnapshots)
        {
            if (snapshot.Template == null)
                continue;

            var restored = Instantiate(snapshot.Template, piecesRoot.transform);
            restored.name = snapshot.Name;
            restored.transform.localPosition = snapshot.LocalPosition;
            restored.transform.localRotation = snapshot.LocalRotation;
            restored.transform.localScale = snapshot.LocalScale;
            restored.SetActive(true);
        }
    }

    private static bool LooksLikeChessMoveCommand(string rawText)
    {
        return ContainsWord(rawText, "move")
            || ContainsWord(rawText, "slide")
            || ContainsWord(rawText, "shift");
    }

    private static bool ContainsWord(string text, string word)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        return Regex.IsMatch(text, $@"\b{Regex.Escape(word)}\b", RegexOptions.IgnoreCase);
    }

    private void ReportVoiceCommand(string rawText, string scheme, string move, string result, bool success)
    {
        lastVoiceRaw = string.IsNullOrWhiteSpace(rawText) ? "-" : rawText;
        lastVoiceScheme = string.IsNullOrWhiteSpace(scheme) ? "-" : scheme;
        lastVoiceMove = string.IsNullOrWhiteSpace(move) ? "-" : move;
        lastVoiceResult = string.IsNullOrWhiteSpace(result) ? "-" : result;
        lastVoiceSucceeded = success;

        Debug.Log($"[ChessVoice] {lastVoiceResult} | raw=\"{lastVoiceRaw}\" scheme={lastVoiceScheme} move={lastVoiceMove}");
        PushVoiceCommandDebug();
    }

    private void PushVoiceCommandDebug()
    {
        if (ChessGameUI.Instance != null)
            ChessGameUI.Instance.UpdateVoiceDebug(lastVoiceRaw, lastVoiceScheme, lastVoiceMove, lastVoiceResult, lastVoiceSucceeded);
    }

    private void PushVoiceHoverDebug()
    {
        if (ChessGameUI.Instance != null)
            ChessGameUI.Instance.UpdateVoiceHover(GetPieceDebugLabel(hoveredPiece));
    }

    private string GetPieceDebugLabel(Renderer piece)
    {
        if (piece == null)
            return "none";

        GetPieceBoardCoordinates(piece.transform, out int x, out int z);
        if (!IsBoardCoordinate(x, z))
            return $"{piece.name} @ {x},{z}";

        string square = GetNotation(x, z);
        if (chessGame == null)
            return $"{piece.name} @ {square}";

        var logicalPiece = chessGame.GetPieceAt(new Position(square));
        if (logicalPiece == null)
            return $"{piece.name} @ {square} (empty)";

        return $"{piece.name} @ {square} ({logicalPiece.Owner} {logicalPiece.GetFenCharacter()})";
    }

    void SnapVisually(int x, int z)
    {
        Vector3 pos = draggedPiece.transform.position;
        pos.x = x;
        pos.z = z;
        pos.y = draggedOriginalY;
        
        SetPieceBoardPosition(draggedPiece.transform, x, z);
        AnimatePieceTo(draggedPiece.transform, pos);
        draggedPiece.material.color = pieceOriginalColor;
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
        if (statusOverride == "DRAW OFFERED")
            statusOverride = "";

        string start = move.OriginalPosition.ToString().ToLower();
        string end = move.NewPosition.ToString().ToLower();
        
        ParsePosition(start, out int sx, out int sz);
        ParsePosition(end, out int ex, out int ez);

        var pieceBefore = chessGame.GetPieceAt(move.OriginalPosition);
        Transform sourceVisual = draggedPiece != null ? draggedPiece.transform : GetVisualPieceAt(sx, sz);
        Transform destinationVisual = GetVisualPieceAt(ex, ez);

        chessGame.MakeMove(move, true);

        if (destinationVisual != null && destinationVisual != sourceVisual)
        {
            Destroy(destinationVisual.gameObject);
        }

        Transform movedPiece = sourceVisual;

        if (draggedPiece != null)
        {
            Vector3 pos = draggedPiece.transform.position;
            pos.x = ex;
            pos.z = ez;
            pos.y = draggedOriginalY;
            SetPieceBoardPosition(draggedPiece.transform, ex, ez);
            AnimatePieceTo(draggedPiece.transform, pos);
            draggedPiece.material.color = pieceOriginalColor;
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
                if (p == movedPiece)
                    continue;

                GetPieceBoardCoordinates(p, out int px, out int pz);
                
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
        int requestRevision = gameRevision;
        
        if (stockfish != null)
        {
            string fen = chessGame.GetFen();
            string bestMoveStr = await stockfish.GetBestMoveAsync(fen);
            if (requestRevision != gameRevision || gameOver || chessGame == null || chessGame.WhoseTurn != Player.Black)
                return;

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
        string status = statusOverride;
        string turn = gameOver ? "Game Over" : chessGame.WhoseTurn == Player.White ? "White's Turn" : "Black's Turn";

        if (string.IsNullOrEmpty(status) && chessGame.IsCheckmated(chessGame.WhoseTurn))
        {
            status = "CHECKMATE!";
            gameOver = true;
        }
        else if (string.IsNullOrEmpty(status) && chessGame.IsStalemated(chessGame.WhoseTurn))
        {
            status = "STALEMATE!";
            gameOver = true;
        }
        else if (string.IsNullOrEmpty(status) && chessGame.IsInCheck(chessGame.WhoseTurn))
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
                GetPieceBoardCoordinates(p, out int px, out int pz);
                if (px == x && pz == z)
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
        SetPieceBoardPosition(piece, tx, tz);
        AnimatePieceTo(piece, pos);
    }

    private void AnimatePieceTo(Transform piece, Vector3 targetPosition)
    {
        if (piece == null)
            return;

        var hoverAnim = piece.GetComponent<ChessPieceHoverAnim>();
        if (hoverAnim != null)
            Destroy(hoverAnim);

        var moveAnim = piece.GetComponent<ChessPieceMoveAnim>();
        if (moveAnim == null)
            moveAnim = piece.gameObject.AddComponent<ChessPieceMoveAnim>();

        moveAnim.Begin(targetPosition, moveAnimationDuration, moveAnimationLiftHeight);
    }

    private void InitializeBoardPositions()
    {
        var piecesRoot = GameObject.Find("ChessPieces");
        if (piecesRoot == null)
            return;

        foreach (Transform piece in piecesRoot.transform)
            SetPieceBoardPosition(
                piece,
                Mathf.RoundToInt(piece.position.x),
                Mathf.RoundToInt(piece.position.z));
    }

    private static void SetPieceBoardPosition(Transform piece, int x, int z)
    {
        if (piece == null)
            return;

        var boardPosition = piece.GetComponent<ChessPieceBoardPosition>();
        if (boardPosition == null)
            boardPosition = piece.gameObject.AddComponent<ChessPieceBoardPosition>();

        boardPosition.Set(x, z);
    }

    private static void GetPieceBoardCoordinates(Transform piece, out int x, out int z)
    {
        var boardPosition = piece != null ? piece.GetComponent<ChessPieceBoardPosition>() : null;
        if (boardPosition != null)
        {
            x = boardPosition.X;
            z = boardPosition.Z;
            return;
        }

        x = piece != null ? Mathf.RoundToInt(piece.position.x) : 0;
        z = piece != null ? Mathf.RoundToInt(piece.position.z) : 0;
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

    private static bool IsBoardCoordinate(int x, int z)
    {
        return x >= 0 && x < 8 && z >= 0 && z < 8;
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

    private static string Normalize(string rawText)
    {
        string normalized = rawText.ToLowerInvariant();
        normalized = Regex.Replace(normalized, @"\bbee\b", "b");
        normalized = Regex.Replace(normalized, @"\bsea\b", "c");
        normalized = Regex.Replace(normalized, @"\bsee\b", "c");
        normalized = Regex.Replace(normalized, @"\bdee\b", "d");
        normalized = Regex.Replace(normalized, @"\bee\b", "e");
        normalized = Regex.Replace(normalized, @"\beff\b", "f");
        normalized = Regex.Replace(normalized, @"\bgee\b", "g");
        normalized = Regex.Replace(normalized, @"\bage\b", "h");
        normalized = Regex.Replace(normalized, @"\bone\b", "1");
        normalized = Regex.Replace(normalized, @"\btwo\b", "2");
        normalized = Regex.Replace(normalized, @"\bthree\b", "3");
        normalized = Regex.Replace(normalized, @"\bfour\b", "4");
        normalized = Regex.Replace(normalized, @"\bfive\b", "5");
        normalized = Regex.Replace(normalized, @"\bsix\b", "6");
        normalized = Regex.Replace(normalized, @"\bseven\b", "7");
        normalized = Regex.Replace(normalized, @"\beight\b", "8");
        return normalized;
    }
}
