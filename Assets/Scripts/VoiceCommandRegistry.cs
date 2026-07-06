using System.Collections.Generic;
using UnityEngine;

/// Global registry of voice-commandable entities and phrases.
public static class VoiceCommandRegistry
{
    public struct Entity
    {
        public string Id;
        public string DisplayName;
        public string[] Keywords;
    }

    public static readonly HashSet<Entity> Subjects = new();
    public static readonly HashSet<Entity> Objects = new();

    public static void RegisterSubject(Entity e)
    {
        Subjects.Add(e);
        Debug.Log($"[Registry] +Subject: {e.DisplayName} ({string.Join(", ", e.Keywords)})");
    }
    public static void UnregisterSubject(Entity e) => Subjects.Remove(e);

    public static void RegisterObject(Entity e)
    {
        Objects.Add(e);
        Debug.Log($"[Registry] +Object: {e.DisplayName} ({string.Join(", ", e.Keywords)})");
    }
    public static void UnregisterObject(Entity e) => Objects.Remove(e);

    public static readonly Dictionary<string, string[]> Predicates = new()
    {
        { "pick_up", new[] { "pick up", "grab", "take", "lift", "hold", "collect" } },
        { "drop",    new[] { "drop", "put down", "release", "let go", "throw", "discard" } },
        { "chop",    new[] { "chop", "cut", "slice", "dice", "mince", "cube" } },
        { "cook",    new[] { "cook", "fry", "boil", "bake", "grill", "roast", "heat", "simmer" } },
        { "serve",   new[] { "serve", "plate", "present", "dish up", "deliver" } },
        { "give",    new[] { "give", "hand", "pass", "i need a", "i need" } },
        { "mix",     new[] { "mix", "stir", "whisk", "blend", "combine", "fold" } },
        { "wash",    new[] { "wash", "rinse", "clean", "scrub" } },
        { "open",    new[] { "open", "unlock", "unwrap", "uncover" } },
        { "fill",    new[] { "fill", "pour into", "top up" } },
    };

    public static readonly Dictionary<string, string[]> StaticPhrases = new()
    {
        { "what_is_this",  new[] { "what is this", "what's this" } },
        { "who_is_that",   new[] { "who is that", "who's that" } },
        { "how_much_time", new[] { "how much time is left", "time left", "timer" } },
        { "where_am_i",    new[] { "where am i", "where are we" } },
        { "what_to_do",    new[] { "what should i do", "what now", "help" } },
        { "what_doing",    new[] { "what are you doing", "what you doing", "whatcha doing" } },
    };
}
