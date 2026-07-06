using System.Collections.Generic;
using System.Linq;

public class GoapState
{
    private Dictionary<string, bool> state = new Dictionary<string, bool>();

    public void Set(string key, bool value)
    {
        state[key] = value;
    }

    public bool Get(string key)
    {
        if (state.TryGetValue(key, out bool val))
            return val;
        return false; // Default to false if not present
    }

    public void Remove(string key)
    {
        state.Remove(key);
    }

    public bool HasSubset(GoapState other)
    {
        foreach (var kvp in other.state)
        {
            if (Get(kvp.Key) != kvp.Value)
                return false;
        }
        return true;
    }

    public GoapState Clone()
    {
        var clone = new GoapState();
        foreach (var kvp in state)
        {
            clone.state.Add(kvp.Key, kvp.Value);
        }
        return clone;
    }

    public void Apply(GoapState effects)
    {
        foreach (var kvp in effects.state)
        {
            state[kvp.Key] = kvp.Value;
        }
    }

    public int GetDifferences(GoapState other)
    {
        int diff = 0;
        foreach (var kvp in other.state)
        {
            if (Get(kvp.Key) != kvp.Value)
            {
                diff++;
            }
        }
        return diff;
    }

    public override string ToString()
    {
        return string.Join(", ", state.Select(kvp => $"{kvp.Key}={kvp.Value}"));
    }
}
