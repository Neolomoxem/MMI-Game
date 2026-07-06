using System.Collections.Generic;
using UnityEngine;

public class GoapAgent : MonoBehaviour
{
    private GoapPlanner _planner;
    private HashSet<GoapAction> _availableActions;
    private Queue<GoapAction> _currentPlan;
    private GoapAction _currentAction;

    public Dictionary<string, object> blackboard = new Dictionary<string, object>();

    [Header("Debug")]
    public string currentGoalStr = "None";
    public string currentActionStr = "Idle";
    public string planStr = "";
    public List<string> worldStateDebug = new List<string>();

    public System.Action<string> OnPlanFailed;
    public System.Action OnPlanFinished;

    private void Awake()
    {
        _planner = new GoapPlanner();
        _availableActions = new HashSet<GoapAction>();
        
        GoapAction[] actions = GetComponents<GoapAction>();
        foreach (GoapAction a in actions)
        {
            _availableActions.Add(a);
        }
    }

    private void Start()
    {
        var parser = FindAnyObjectByType<VoiceCommandParser>();
        if (parser != null)
        {
            parser.OnCommandParsed += HandleCommand;
        }
    }

    private void OnDestroy()
    {
        var parser = FindAnyObjectByType<VoiceCommandParser>();
        if (parser != null)
        {
            parser.OnCommandParsed -= HandleCommand;
        }
    }

    private void HandleCommand(VoiceCommandParser.ParseResult result)
    {
        // Intercept a "cook" command
        if (result.predicate.ToLowerInvariant() == "cook" && !string.IsNullOrEmpty(result.obj))
        {
            Debug.Log($"[GoapAgent] Received voice command to cook: {result.obj}");
            GoapState goal = new GoapState();
            goal.Set("has_cooked_item", true);
            blackboard["target_item_name"] = result.obj;
            GiveGoal(goal, $"Cook {result.obj}");
        }
        // Intercept a "fill" command
        else if (result.predicate.ToLowerInvariant() == "fill" && !string.IsNullOrEmpty(result.obj))
        {
            Debug.Log($"[GoapAgent] Received voice command to fill: {result.obj}");
            GoapState goal = new GoapState();
            if (result.obj.ToLowerInvariant().Contains("pot"))
            {
                goal.Set("pot_has_water", true);
                GiveGoal(goal, $"Fill {result.obj}");
            }
        }
        else if (result.predicate.ToLowerInvariant() == "chop" && !string.IsNullOrEmpty(result.obj))
        {
            Debug.Log($"[GoapAgent] Received voice command to chop: {result.obj}");
            GoapState goal = new GoapState();
            goal.Set("chopped_item", true);
            blackboard["target_item_name"] = result.obj;
            GiveGoal(goal, $"Chop {result.obj}");
        }
        else if (result.predicate.ToLowerInvariant() == "mix" && !string.IsNullOrEmpty(result.obj))
        {
            Debug.Log($"[GoapAgent] Received voice command to mix: {result.obj}");
            GoapState goal = new GoapState();
            goal.Set("mixed_item", true);
            blackboard["target_item_name"] = result.obj;
            GiveGoal(goal, $"Mix {result.obj}");
        }
        else if (result.predicate.ToLowerInvariant() == "wash" && !string.IsNullOrEmpty(result.obj))
        {
            Debug.Log($"[GoapAgent] Received voice command to wash: {result.obj}");
            GoapState goal = new GoapState();
            goal.Set("washed_item", true);
            blackboard["target_item_name"] = result.obj;
            GiveGoal(goal, $"Wash {result.obj}");
        }
        else if (result.predicate.ToLowerInvariant() == "fry" && !string.IsNullOrEmpty(result.obj))
        {
            Debug.Log($"[GoapAgent] Received voice command to fry: {result.obj}");
            GoapState goal = new GoapState();
            goal.Set("fried_item", true);
            blackboard["target_item_name"] = result.obj;
            GiveGoal(goal, $"Fry {result.obj}");
        }
        else if (result.predicate.ToLowerInvariant() == "pick_up" && !string.IsNullOrEmpty(result.obj))
        {
            Debug.Log($"[GoapAgent] Received voice command to pick up: {result.obj}");
            GoapState goal = new GoapState();
            goal.Set("has_item", true);
            blackboard["target_item_name"] = result.obj;
            GiveGoal(goal, $"Pick up {result.obj}");
        }
    }

    /// <summary>
    /// Evaluates the current state of the world relevant to this agent.
    /// This should be overridden or populated by checking sensors.
    /// </summary>
    public virtual GoapState GetWorldState()
    {
        GoapState state = new GoapState();
        
        var carry = GetComponent<SousChefCarry>();
        if (carry != null)
        {
            state.Set("has_pot", carry.HeldItem != null && carry.HeldItem.name.Contains("Pot"));
            state.Set("hands_free", carry.HeldItem == null);
        }

        return state;
    }

    public async void GiveGoal(GoapState goal, string goalName = "Custom Goal")
    {
        currentGoalStr = goalName;
        GoapState worldState = GetWorldState();

        // Debug state
        worldStateDebug.Clear();
        worldStateDebug.Add("== WORLD STATE ==");
        worldStateDebug.Add(worldState.ToString());

        // Cancel existing plan
        if (_currentAction != null)
        {
            _currentAction.IsRunning = false;
            _currentAction.IsFailed = true;
        }

        currentActionStr = "Planning...";

        // 1. Prepare data on Main Thread
        var usableActions = new HashSet<GoapAction>();
        foreach (var a in _availableActions)
        {
            a.ResetAction();
            if (a.CheckProceduralPrecondition(gameObject))
            {
                usableActions.Add(a);
            }
        }

        // 2. Run planning on background thread
        Queue<GoapAction> queue = null;
        await System.Threading.Tasks.Task.Run(() => 
        {
            queue = _planner.PlanAsync(usableActions, worldState, goal);
        });

        // 3. Main thread resumes
        _currentPlan = queue;

        if (_currentPlan != null && _currentPlan.Count > 0)
        {
            planStr = "";
            foreach (var a in _currentPlan) planStr += a.GetType().Name + " -> ";
            Debug.Log($"[GoapAgent] Plan found for {goalName}: {planStr}");
            
            _currentAction = _currentPlan.Dequeue();
            _currentAction.ResetAction();
            currentActionStr = _currentAction.GetType().Name;
        }
        else
        {
            Debug.LogWarning($"[GoapAgent] Failed to find a plan for {goalName}");
            currentActionStr = "Failed to Plan";
            OnPlanFailed?.Invoke("No valid plan found.");
            _currentAction = null;
        }
    }

    public void CancelPlan()
    {
        _currentPlan = null;
        _currentAction = null;
        currentActionStr = "Idle";
        currentGoalStr = "None";
        planStr = "";
    }

    private void Update()
    {
        if (_currentAction != null)
        {
            if (_currentAction.IsDone)
            {
                Debug.Log($"[GoapAgent] Completed action: {_currentAction.GetType().Name}");
                if (_currentPlan != null && _currentPlan.Count > 0)
                {
                    _currentAction = _currentPlan.Dequeue();
                    _currentAction.ResetAction();
                    currentActionStr = _currentAction.GetType().Name;
                }
                else
                {
                    Debug.Log($"[GoapAgent] Plan finished successfully!");
                    _currentAction = null;
                    currentActionStr = "Idle";
                    currentGoalStr = "None";
                    OnPlanFinished?.Invoke();
                }
            }
            else if (_currentAction.IsFailed)
            {
                Debug.LogWarning($"[GoapAgent] Action failed: {_currentAction.GetType().Name}. Aborting plan.");
                _currentAction = null;
                currentActionStr = "Idle";
                OnPlanFailed?.Invoke("Action execution failed.");
            }
            else
            {
                // Perform the action
                bool done = _currentAction.Perform(gameObject);
                if (done && !_currentAction.IsFailed)
                {
                    _currentAction.IsDone = true;
                }
            }
        }
    }
}
