using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Chess-focused voice command parser. It extracts move intent, piece hints, source
/// hints, and target locations from loose word order.
/// </summary>
public class VoiceCommandParser : MonoBehaviour
{
    [Header("Debug")]
    [SerializeField] private bool verboseLogging = true;

    public System.Action<ParseResult> OnCommandParsed;
    public System.Action<string, int> OnNoMatch;

    public struct ScoredItem
    {
        public string label;
        public int score;
        public bool matched;
    }

    public struct DebugReport
    {
        public string rawText;
        public string stage;
        public string decision;
        public string matchedPhrase;
        public List<ScoredItem> staticScores;
        public List<ScoredItem> subjectScores;
        public List<ScoredItem> predicateScores;
        public List<ScoredItem> objectScores;
        public int staticThreshold;
        public int spoThreshold;
    }

    public DebugReport LastReport { get; private set; }

    public struct ParseResult
    {
        public string matchType;
        public string staticCommand;
        public string predicate;
        public string subject;
        public string obj;
        public int score;
        public string rawText;

        public string pieceName;
        public string sourceSquare;
        public string targetSquare;
        public string targetDescription;
        public string castleSide;
        public bool usesHoveredPiece;
        public bool isCastle;
        public bool hasRelativeTarget;
        public int relativeFileOffset;
        public int relativeRankOffset;

        public bool IsStatic => matchType == "static";
        public bool IsSpo => matchType == "spo";
        public bool IsChessMove => matchType == "chess_move";
        public bool HasSubject => !string.IsNullOrEmpty(subject);
        public bool HasObject => !string.IsNullOrEmpty(obj);
        public bool HasPieceHint => !string.IsNullOrEmpty(pieceName);
        public bool HasSourceSquare => !string.IsNullOrEmpty(sourceSquare);
        public bool HasTargetSquare => !string.IsNullOrEmpty(targetSquare);
    }

    private struct Token
    {
        public string Value;
        public int Index;
    }

    private struct SquareMention
    {
        public string Square;
        public int TokenIndex;
    }

    public void OnDictationResult(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        string rawText = text.Trim();
        Log($"Parsing: \"{rawText}\"");

        if (TryParseStaticCommand(rawText, out ParseResult staticResult))
        {
            LastReport = BuildReport(rawText, "static", staticResult.staticCommand);
            Log($"Static command: {staticResult.staticCommand}");
            OnCommandParsed?.Invoke(staticResult);
            return;
        }

        if (TryParseChessMove(rawText, out ParseResult moveResult))
        {
            LastReport = BuildReport(rawText, "chess_move", BuildMoveDecision(moveResult));
            Log($"Chess move: {BuildMoveDecision(moveResult)}");
            OnCommandParsed?.Invoke(moveResult);
            return;
        }

        LastReport = BuildReport(rawText, "none", "no chess command");
        Log("No chess command match");
        OnNoMatch?.Invoke(rawText, 0);
    }

    public void SimulateCommand(ParseResult result)
    {
        Log($"Simulating command: {BuildMoveDecision(result)}");
        OnCommandParsed?.Invoke(result);
    }

    public static bool TryParseChessMove(string rawText, out ParseResult result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(rawText))
            return false;

        var tokens = Tokenize(rawText);
        if (tokens.Count == 0)
            return false;

        bool hasMoveIntent = HasAnyToken(tokens, "move", "play", "go", "put", "place", "send", "slide", "shift", "capture", "captures", "take", "takes");
        bool usesHoveredPiece = HasAnyToken(tokens, "this", "that", "hovered", "selected");
        bool isCastle = HasAnyToken(tokens, "castle", "castles", "castling");
        string castleSide = isCastle ? ResolveCastleSide(tokens) : null;
        string pieceName = ResolvePieceName(tokens);

        var squares = FindSquares(tokens, out HashSet<int> squareTokenIndices, ref pieceName);
        ResolveSquares(tokens, squares, out string sourceSquare, out string targetSquare);

        bool hasRelativeTarget = TryResolveRelativeTarget(tokens, out int fileOffset, out int rankOffset, out string relativeDescription);
        if (isCastle && string.IsNullOrEmpty(castleSide))
            castleSide = HasAnyToken(tokens, "queen", "queenside", "long") ? "queen" : "king";

        if (!string.IsNullOrEmpty(targetSquare) && !hasMoveIntent)
            hasMoveIntent = pieceName != null || usesHoveredPiece || !string.IsNullOrEmpty(sourceSquare) || LooksLikeShortChessCommand(tokens, squareTokenIndices);

        if (!isCastle && !hasMoveIntent && !hasRelativeTarget)
            return false;

        if (!isCastle && string.IsNullOrEmpty(targetSquare) && !hasRelativeTarget)
            return false;

        string subject = !string.IsNullOrEmpty(sourceSquare)
            ? sourceSquare
            : usesHoveredPiece ? "this" : pieceName;
        string obj = isCastle
            ? $"{castleSide} side castle"
            : !string.IsNullOrEmpty(targetSquare) ? targetSquare : relativeDescription;

        result = new ParseResult
        {
            matchType = "chess_move",
            predicate = "move",
            subject = subject,
            obj = obj,
            score = 100,
            rawText = rawText,
            pieceName = pieceName,
            sourceSquare = sourceSquare,
            targetSquare = targetSquare,
            targetDescription = obj,
            castleSide = castleSide,
            usesHoveredPiece = usesHoveredPiece,
            isCastle = isCastle,
            hasRelativeTarget = hasRelativeTarget,
            relativeFileOffset = fileOffset,
            relativeRankOffset = rankOffset
        };

        return true;
    }

    private static bool TryParseStaticCommand(string rawText, out ParseResult result)
    {
        result = default;
        var tokens = Tokenize(rawText);
        string command = null;

        if (HasPhrase(tokens, "new", "game") || HasPhrase(tokens, "start", "new", "game"))
            command = "new_game";
        else if (HasAnyToken(tokens, "restart", "reset"))
            command = "restart";
        else if (HasAnyToken(tokens, "resign", "surrender"))
            command = "resign";
        else if (HasPhrase(tokens, "offer", "draw") || HasPhrase(tokens, "draw", "offer"))
            command = "offer_draw";
        else if (HasAnyToken(tokens, "exit", "quit"))
            command = "exit";

        if (command == null)
            return false;

        result = new ParseResult
        {
            matchType = "static",
            staticCommand = command,
            score = 100,
            rawText = rawText
        };
        return true;
    }

    private static List<Token> Tokenize(string rawText)
    {
        var tokens = new List<Token>();
        string lower = rawText.ToLowerInvariant();
        MatchCollection matches = Regex.Matches(lower, @"[a-z0-9]+");

        for (int i = 0; i < matches.Count; i++)
        {
            string value = NormalizeToken(matches[i].Value);
            if (!string.IsNullOrEmpty(value))
                tokens.Add(new Token { Value = value, Index = tokens.Count });
        }

        return tokens;
    }

    private static string NormalizeToken(string token)
    {
        switch (token)
        {
            case "bee":
            case "be":
                return "b";
            case "sea":
            case "see":
                return "c";
            case "dee":
                return "d";
            case "ee":
                return "e";
            case "eff":
                return "f";
            case "gee":
                return "g";
            case "aitch":
            case "age":
                return "h";
            case "won":
            case "one":
                return "1";
            case "two":
                return "2";
            case "three":
                return "3";
            case "four":
            case "for":
                return "4";
            case "five":
                return "5";
            case "six":
                return "6";
            case "seven":
                return "7";
            case "eight":
            case "ate":
                return "8";
            case "night":
                return "knight";
            case "horsie":
            case "horse":
                return "knight";
            default:
                return token;
        }
    }

    private static List<SquareMention> FindSquares(List<Token> tokens, out HashSet<int> squareTokenIndices, ref string pieceName)
    {
        var squares = new List<SquareMention>();
        squareTokenIndices = new HashSet<int>();

        for (int i = 0; i < tokens.Count; i++)
        {
            string token = tokens[i].Value;

            if (TryReadSanToken(token, out string sanPiece, out string sanSquare))
            {
                if (pieceName == null && sanPiece != null)
                    pieceName = sanPiece;

                squares.Add(new SquareMention { Square = sanSquare, TokenIndex = i });
                squareTokenIndices.Add(i);
                continue;
            }

            if (TryReadCoordinateMoveToken(token, out string sourceSquare, out string targetSquare))
            {
                squares.Add(new SquareMention { Square = sourceSquare, TokenIndex = i });
                squares.Add(new SquareMention { Square = targetSquare, TokenIndex = i });
                squareTokenIndices.Add(i);
                continue;
            }

            if (IsCompactSquare(token))
            {
                squares.Add(new SquareMention { Square = token, TokenIndex = i });
                squareTokenIndices.Add(i);
                continue;
            }

            if (IsFileToken(token) && i + 1 < tokens.Count && IsRankToken(tokens[i + 1].Value))
            {
                squares.Add(new SquareMention { Square = token + tokens[i + 1].Value, TokenIndex = i });
                squareTokenIndices.Add(i);
                squareTokenIndices.Add(i + 1);
                i++;
            }
        }

        return squares;
    }

    private static void ResolveSquares(List<Token> tokens, List<SquareMention> squares, out string sourceSquare, out string targetSquare)
    {
        sourceSquare = null;
        targetSquare = null;

        foreach (var square in squares)
        {
            string previous = square.TokenIndex > 0 ? tokens[square.TokenIndex - 1].Value : "";
            if (previous == "from")
                sourceSquare = square.Square;
            else if (previous == "to" || previous == "toward" || previous == "onto" || previous == "on")
                targetSquare = square.Square;
        }

        if (targetSquare == null && squares.Count > 0)
        {
            var last = squares[squares.Count - 1];
            string previous = last.TokenIndex > 0 ? tokens[last.TokenIndex - 1].Value : "";
            if (previous != "from" || squares.Count > 1)
                targetSquare = last.Square;
        }

        if (sourceSquare == null && squares.Count > 1)
        {
            foreach (var square in squares)
            {
                if (square.Square != targetSquare)
                {
                    sourceSquare = square.Square;
                    break;
                }
            }
        }
    }

    private static string ResolvePieceName(List<Token> tokens)
    {
        foreach (var token in tokens)
        {
            if (TryGetPieceName(token.Value, out string pieceName))
                return pieceName;
        }

        return null;
    }

    private static bool TryGetPieceName(string token, out string pieceName)
    {
        pieceName = null;
        switch (token)
        {
            case "pawn":
            case "pawns":
                pieceName = "pawn";
                return true;
            case "knight":
            case "knights":
            case "n":
                pieceName = "knight";
                return true;
            case "bishop":
            case "bishops":
                pieceName = "bishop";
                return true;
            case "rook":
            case "rooks":
                pieceName = "rook";
                return true;
            case "queen":
            case "queens":
            case "q":
                pieceName = "queen";
                return true;
            case "king":
            case "kings":
            case "k":
                pieceName = "king";
                return true;
            default:
                return false;
        }
    }

    private static bool TryReadSanToken(string token, out string pieceName, out string square)
    {
        pieceName = null;
        square = null;

        Match pieceMove = Regex.Match(token, @"^([nbrqk])x?([a-h][1-8])$");
        if (pieceMove.Success)
        {
            pieceName = PieceLetterToName(pieceMove.Groups[1].Value[0]);
            square = pieceMove.Groups[2].Value;
            return true;
        }

        Match pawnCapture = Regex.Match(token, @"^[a-h]x?([a-h][1-8])$");
        if (pawnCapture.Success)
        {
            pieceName = "pawn";
            square = pawnCapture.Groups[1].Value;
            return true;
        }

        return false;
    }

    private static bool TryReadCoordinateMoveToken(string token, out string sourceSquare, out string targetSquare)
    {
        sourceSquare = null;
        targetSquare = null;

        Match match = Regex.Match(token, @"^([a-h][1-8])([a-h][1-8])(?:[nbrq])?$");
        if (!match.Success)
            return false;

        sourceSquare = match.Groups[1].Value;
        targetSquare = match.Groups[2].Value;
        return true;
    }

    private static bool TryResolveRelativeTarget(List<Token> tokens, out int fileOffset, out int rankOffset, out string description)
    {
        fileOffset = 0;
        rankOffset = 0;
        description = null;

        for (int i = 0; i < tokens.Count; i++)
        {
            string direction = tokens[i].Value;
            if (!IsDirection(direction))
                continue;

            int amount = 1;
            if (i > 0 && TryParseAmount(tokens[i - 1].Value, out int before))
                amount = before;
            else if (i + 1 < tokens.Count && TryParseAmount(tokens[i + 1].Value, out int after))
                amount = after;

            switch (direction)
            {
                case "left":
                    fileOffset -= amount;
                    break;
                case "right":
                    fileOffset += amount;
                    break;
                case "forward":
                case "up":
                    rankOffset += amount;
                    break;
                case "back":
                case "backward":
                case "down":
                    rankOffset -= amount;
                    break;
            }
        }

        if (fileOffset == 0 && rankOffset == 0)
            return false;

        description = $"{fileOffset:+#;-#;0},{rankOffset:+#;-#;0}";
        return true;
    }

    private static bool TryParseAmount(string token, out int amount)
    {
        return int.TryParse(token, out amount) && amount >= 1 && amount <= 8;
    }

    private static string ResolveCastleSide(List<Token> tokens)
    {
        if (HasAnyToken(tokens, "queen", "queenside", "long"))
            return "queen";

        if (HasAnyToken(tokens, "king", "kingside", "short"))
            return "king";

        return null;
    }

    private static bool LooksLikeShortChessCommand(List<Token> tokens, HashSet<int> squareTokenIndices)
    {
        if (tokens.Count == 1 && squareTokenIndices.Contains(0))
            return true;

        if (tokens.Count <= 3)
        {
            foreach (var token in tokens)
            {
                if (TryGetPieceName(token.Value, out _))
                    return true;
            }
        }

        return false;
    }

    private static bool HasAnyToken(List<Token> tokens, params string[] values)
    {
        foreach (var token in tokens)
        {
            foreach (string value in values)
            {
                if (token.Value == value)
                    return true;
            }
        }

        return false;
    }

    private static bool HasPhrase(List<Token> tokens, params string[] phrase)
    {
        if (phrase.Length == 0 || phrase.Length > tokens.Count)
            return false;

        for (int i = 0; i <= tokens.Count - phrase.Length; i++)
        {
            bool matched = true;
            for (int j = 0; j < phrase.Length; j++)
            {
                if (tokens[i + j].Value != phrase[j])
                {
                    matched = false;
                    break;
                }
            }

            if (matched)
                return true;
        }

        return false;
    }

    private static bool IsCompactSquare(string token)
    {
        return token.Length == 2 && IsFileToken(token[0].ToString()) && IsRankToken(token[1].ToString());
    }

    private static bool IsFileToken(string token)
    {
        return token.Length == 1 && token[0] >= 'a' && token[0] <= 'h';
    }

    private static bool IsRankToken(string token)
    {
        return token.Length == 1 && token[0] >= '1' && token[0] <= '8';
    }

    private static bool IsDirection(string token)
    {
        return token == "left" || token == "right" || token == "forward" || token == "back" || token == "backward" || token == "up" || token == "down";
    }

    private static string PieceLetterToName(char letter)
    {
        switch (char.ToLowerInvariant(letter))
        {
            case 'n':
                return "knight";
            case 'b':
                return "bishop";
            case 'r':
                return "rook";
            case 'q':
                return "queen";
            case 'k':
                return "king";
            default:
                return null;
        }
    }

    private static DebugReport BuildReport(string rawText, string stage, string decision)
    {
        return new DebugReport
        {
            rawText = rawText,
            stage = stage,
            decision = decision,
            matchedPhrase = decision,
            staticScores = new List<ScoredItem>(),
            subjectScores = new List<ScoredItem>(),
            predicateScores = new List<ScoredItem>(),
            objectScores = new List<ScoredItem>()
        };
    }

    private static string BuildMoveDecision(ParseResult result)
    {
        if (result.IsStatic)
            return result.staticCommand;

        if (result.isCastle)
            return $"castle {result.castleSide}";

        string source = !string.IsNullOrEmpty(result.sourceSquare)
            ? result.sourceSquare
            : result.usesHoveredPiece ? "this" : result.pieceName ?? "?";
        string target = !string.IsNullOrEmpty(result.targetSquare)
            ? result.targetSquare
            : result.targetDescription ?? "?";
        return $"{source} -> {target}";
    }

    private void Log(string msg)
    {
        if (verboseLogging)
            Debug.Log($"[VoiceCmd] {msg}");
    }
}
