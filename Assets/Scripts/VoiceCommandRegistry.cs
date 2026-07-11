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
        { "move",    new[] { "move", "slide", "shift" } },
    };

    public static readonly Dictionary<string, string[]> StaticPhrases = new()
    {
        { "what_is_this",  new[] { "what is this", "what's this" } },
        { "who_is_that",   new[] { "who is that", "who's that" } },
        { "where_am_i",    new[] { "where am i", "where are we" } },
        { "what_to_do",    new[] { "what should i do", "what now", "help" } },
        { "what_doing",    new[] { "what are you doing", "what you doing", "whatcha doing" } },
        { "new_game",      new[] { "new game", "start new game", "start a new game" } },
        { "restart",       new[] { "restart", "restart game", "restart the game" } },
        { "resign",        new[] { "resign", "i resign", "resign game" } },
        { "offer_draw",    new[] { "offer draw", "offer a draw", "draw offer" } },
        { "exit",          new[] { "exit", "quit", "exit game", "quit game" } },
    };
}
