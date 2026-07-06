using System.Collections;
using UnityEngine;

public abstract class GoapAction : MonoBehaviour
{
    public float Cost = 1f;

    public GoapState Preconditions { get; private set; }
    public GoapState Effects { get; private set; }

    public bool IsRunning { get; set; }
    public bool IsDone { get; set; }
    public bool IsFailed { get; set; }

    public GoapAction()
    {
        Preconditions = new GoapState();
        Effects = new GoapState();
    }

    /// <summary>
    /// Set up preconditions and effects here.
    /// </summary>
    public abstract void Setup();

    void Awake()
    {
        Setup();
    }

    /// <summary>
    /// Check if the action can dynamically run right now (e.g., target is alive/exists).
    /// Called by planner during planning phase.
    /// </summary>
    public virtual bool CheckProceduralPrecondition(GameObject agent)
    {
        return true;
    }

    /// <summary>
    /// Called once before the action starts executing.
    /// </summary>
    public virtual void ResetAction()
    {
        IsRunning = false;
        IsDone = false;
        IsFailed = false;
    }

    /// <summary>
    /// Called every frame while the action is running.
    /// Returns true if the action is complete.
    /// </summary>
    public abstract bool Perform(GameObject agent);

    public void AddPrecondition(string key, bool value)
    {
        Preconditions.Set(key, value);
    }

    public void AddEffect(string key, bool value)
    {
        Effects.Set(key, value);
    }
}
