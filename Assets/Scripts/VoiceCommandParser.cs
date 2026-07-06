using UnityEngine;
using FuzzySharp;

/// <summary>
/// Two-stage voice command parser.
/// Stage 1: fuzzy match against static phrases (threshold 75).
/// Stage 2: Subject-Predicate-Object matching against registered entities (threshold 60).
/// Verbose reasoning logs throughout.
/// </summary>
public class VoiceCommandParser : MonoBehaviour
{
    [Header("Thresholds")]
    [SerializeField, Range(0, 100)] private int staticThreshold = 90;
    [SerializeField, Range(0, 100)] private int spoThreshold = 60;

    [Header("Debug")]
    [SerializeField] private bool verboseLogging = true;
    [SerializeField] private bool showDebugOverlay = true;

    /// <summary>Fired when a command is successfully parsed.</summary>
    public System.Action<ParseResult> OnCommandParsed;

    /// <summary>Fired when nothing matches above thresholds.</summary>
    public System.Action<string, int> OnNoMatch;

    // ─── Debug Report ───

    public struct ScoredItem
    {
        public string label;
        public int score;
        public bool matched;
    }

    public struct DebugReport
    {
        public string rawText;
        public string stage; // "static" or "spo"
        public string decision;
        public string matchedPhrase; // exact variant that triggered the match
        public System.Collections.Generic.List<ScoredItem> staticScores;
        public System.Collections.Generic.List<ScoredItem> subjectScores;
        public System.Collections.Generic.List<ScoredItem> predicateScores;
        public System.Collections.Generic.List<ScoredItem> objectScores;
        public int staticThreshold;
        public int spoThreshold;
    }

    public DebugReport LastReport { get; private set; }

    // ─── Result ───

    public struct ParseResult
    {
        public string matchType;      // "static" or "spo"
        public string staticCommand;  // e.g. "what_is_this"
        public string predicate;      // e.g. "chop"
        public string subject;        // null if not found
        public string obj;            // null if not found
        public int score;
        public string rawText;

        public bool IsStatic => matchType == "static";
        public bool IsSpo => matchType == "spo";
        public bool HasSubject => !string.IsNullOrEmpty(subject);
        public bool HasObject => !string.IsNullOrEmpty(obj);
    }

    // ─── Entry Point ───

    public void OnDictationResult(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        text = text.ToLowerInvariant().Trim();

        Log($"── Parsing: \"{text}\" ──");

        // Stage 1: static phrases
        var staticResult = TryStaticMatch(text);
        if (staticResult != null)
        {
            Log($"  ✓ Stage 1 MATCH → {staticResult.Value.staticCommand} (score: {staticResult.Value.score})");
            OnCommandParsed?.Invoke(staticResult.Value);
            return;
        }

        Log("  Stage 1: no static match");

        // Stage 2: SPO matching
        var spoResult = TrySpoMatch(text);
        if (spoResult != null)
        {
            Log($"  ✓ Stage 2 MATCH → pred={spoResult.Value.predicate}" +
                (spoResult.Value.HasSubject ? $" subj={spoResult.Value.subject}" : "") +
                (spoResult.Value.HasObject ? $" obj={spoResult.Value.obj}" : "") +
                $" (score: {spoResult.Value.score})");
            OnCommandParsed?.Invoke(spoResult.Value);
            return;
        }

        Log($"  ✗ No match (best SPO score: {_lastSpoScore})");
        OnNoMatch?.Invoke(text, _lastSpoScore);
    }

    /// <summary>
    /// Simulates a successful parse result, bypassing the dictation and fuzzy matching.
    /// </summary>
    public void SimulateCommand(ParseResult result)
    {
        Log($"── Simulating Command: pred={result.predicate} subj={result.subject} obj={result.obj} ──");
        OnCommandParsed?.Invoke(result);
    }

    // ─── Stage 1: Static Phrase Matching ───

    private ParseResult? TryStaticMatch(string text)
    {
        string bestCmd = null;
        string bestPhrase = null;
        int bestScore = 0;
        var staticScores = new System.Collections.Generic.List<ScoredItem>();

        foreach (var kvp in VoiceCommandRegistry.StaticPhrases)
        {
            int bestForCmd = 0;
            foreach (var phrase in kvp.Value)
            {
                int score = Fuzz.PartialRatio(text, phrase);
                Log($"    static \"{phrase}\" → {score}");
                if (score > bestForCmd) bestForCmd = score;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestCmd = kvp.Key;
                    bestPhrase = phrase;
                }
            }
            staticScores.Add(new ScoredItem { label = kvp.Key, score = bestForCmd, matched = bestForCmd >= staticThreshold });
        }
        staticScores.Sort((a, b) => b.score.CompareTo(a.score));

        var report = LastReport;
        report.staticScores = staticScores;
        LastReport = report;

        if (bestScore >= staticThreshold && bestCmd != null)
        {
            LastReport = new DebugReport
            {
                rawText = text,
                stage = "static",
                decision = bestCmd,
                matchedPhrase = bestPhrase,
                staticScores = staticScores,
                staticThreshold = staticThreshold
            };
            return new ParseResult
            {
                matchType = "static",
                staticCommand = bestCmd,
                score = bestScore,
                rawText = text
            };
        }

        return null;
    }

    // ─── Stage 2: SPO Matching ───

    private int _lastSpoScore; // for logging

    private ParseResult? TrySpoMatch(string text)
    {
        string bestSubj = null, bestSubjName = null;
        int bestSubjScore = 0;
        var subjScores = new System.Collections.Generic.List<ScoredItem>();

        string bestPred = null;
        int bestPredScore = 0;
        var predScores = new System.Collections.Generic.List<ScoredItem>();

        string bestObj = null, bestObjName = null;
        int bestObjScore = 0;
        var objScores = new System.Collections.Generic.List<ScoredItem>();

        // ── Match subjects ──
        foreach (var s in VoiceCommandRegistry.Subjects)
        {
            int bestForS = 0;
            foreach (var kw in s.Keywords)
            {
                int score = Fuzz.PartialRatio(text, kw);
                if (score > bestForS) bestForS = score;
                if (score > bestSubjScore)
                {
                    bestSubjScore = score;
                    bestSubj = s.DisplayName;
                    bestSubjName = kw;
                }
            }
            subjScores.Add(new ScoredItem { label = s.DisplayName, score = bestForS, matched = bestForS >= spoThreshold });
        }
        subjScores.Sort((a, b) => b.score.CompareTo(a.score));

        if (bestSubjScore >= spoThreshold)
            Log($"    subj: \"{bestSubj}\" via \"{bestSubjName}\" ({bestSubjScore})");
        else
            Log($"    subj: none (best={bestSubjName}@{bestSubjScore})");

        // ── Match predicates ──
        foreach (var kvp in VoiceCommandRegistry.Predicates)
        {
            int bestForP = 0;
            foreach (var kw in kvp.Value)
            {
                int score = Fuzz.PartialRatio(text, kw);
                if (score > bestForP) bestForP = score;
                if (score > bestPredScore)
                {
                    bestPredScore = score;
                    bestPred = kvp.Key;
                }
            }
            predScores.Add(new ScoredItem { label = kvp.Key, score = bestForP, matched = bestForP >= spoThreshold });
        }
        predScores.Sort((a, b) => b.score.CompareTo(a.score));

        if (bestPredScore >= spoThreshold)
            Log($"    pred: \"{bestPred}\" ({bestPredScore})");
        else
            Log($"    pred: none ({bestPredScore})");

        // ── Match objects ──
        foreach (var o in VoiceCommandRegistry.Objects)
        {
            int bestForO = 0;
            foreach (var kw in o.Keywords)
            {
                int score = Fuzz.PartialRatio(text, kw);
                if (score > bestForO) bestForO = score;
                if (score > bestObjScore)
                {
                    bestObjScore = score;
                    bestObj = o.DisplayName;
                    bestObjName = kw;
                }
            }
            objScores.Add(new ScoredItem { label = o.DisplayName, score = bestForO, matched = bestForO >= spoThreshold });
        }
        objScores.Sort((a, b) => b.score.CompareTo(a.score));

        // ── Resolve deictic references ──
        // "this" → currently held object    "that" → focused object
        int thisScore = Fuzz.PartialRatio(text, "this");
        int thatScore = Fuzz.PartialRatio(text, "that");
        string deicticWord = null;
        string deicticTarget = null;
        int deicticScore = 0;

        if (thisScore > thatScore && thisScore > bestObjScore)
        {
            var carry = FindAnyObjectByType<PlayerCarry>();
            if (carry != null)
            {
                var heldVo = carry.HeldVoiceObject;
                if (heldVo != null)
                {
                    deicticScore = thisScore;
                    deicticWord = "this";
                    deicticTarget = heldVo.DisplayName;
                }
            }
        }
        else if (thatScore > bestObjScore)
        {
            var focus = FindAnyObjectByType<PlayerFocus>();
            if (focus != null && focus.FocusedVoiceObject != null)
            {
                deicticScore = thatScore;
                deicticWord = "that";
                deicticTarget = focus.FocusedVoiceObject.DisplayName;
            }
        }

        if (deicticTarget != null)
        {
            bestObjScore = deicticScore;
            bestObj = $"{deicticWord}→{deicticTarget}";
            bestObjName = deicticWord;
            Log($"    obj: \"{deicticTarget}\" via deictic \"{deicticWord}\" ({deicticScore})");
        }

        if (bestObjScore >= spoThreshold)
            Log($"    obj: \"{bestObj}\" via \"{bestObjName}\" ({bestObjScore})");
        else
            Log($"    obj: none (best={bestObjName}@{bestObjScore})");

        _lastSpoScore = Mathf.Max(bestPredScore, bestSubjScore, bestObjScore);

        // Populate debug report
        LastReport = new DebugReport
        {
            rawText = text,
            stage = "spo",
            decision = bestPredScore >= spoThreshold
                ? $"pred={bestPred}" + (bestSubjScore >= spoThreshold ? $" subj={bestSubj}" : "") + (bestObjScore >= spoThreshold ? $" obj={bestObj}" : "")
                : "no predicate match",
            subjectScores = subjScores,
            predicateScores = predScores,
            objectScores = objScores,
            spoThreshold = spoThreshold
        };

        // Predicate is mandatory; subject and object are optional bonuses
        if (bestPredScore < spoThreshold)
        {
            Log("    → predicate below threshold, no SPO match");
            return null;
        }

        return new ParseResult
        {
            matchType = "spo",
            predicate = bestPred,
            subject = bestSubjScore >= spoThreshold ? bestSubj : null,
            obj = bestObjScore >= spoThreshold ? bestObj : null,
            score = bestPredScore,
            rawText = text
        };
    }

    // ─── Helpers ───

    private void Log(string msg)
    {
        if (verboseLogging) Debug.Log($"[VoiceCmd] {msg}");
    }
}
