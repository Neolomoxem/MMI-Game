using UnityEngine;

public class Action_BoilPot : GoapAction
{
    private float timer = 0f;
    private StoveStation stove;
    private SousChefAI ai;

    public override void Setup()
    {
        AddPrecondition("pot_has_water", true);
        AddPrecondition("pot_on_stove", true);
        AddEffect("pot_boiling", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        timer = 0f;
        ai = null;
        stove = null; // We'll get it from blackboard in Perform
    }

    public override bool CheckProceduralPrecondition(GameObject agent)
    {
        return FindAnyObjectByType<StoveStation>() != null;
    }

    public override bool Perform(GameObject agent)
    {
        if (stove == null)
        {
            var blackboard = agent.GetComponent<GoapAgent>().blackboard;
            if (blackboard.ContainsKey("active_stove"))
            {
                var stoveObj = blackboard["active_stove"] as GameObject;
                if (stoveObj != null) stove = stoveObj.GetComponent<StoveStation>();
            }
            if (stove == null) stove = FindAnyObjectByType<StoveStation>(); // fallback
        }
        if (stove == null)
        {
            IsFailed = true;
            return true;
        }

        if (ai == null) ai = agent.GetComponent<SousChefAI>();

        if (!IsRunning)
        {
            IsRunning = true;
            ai.StopAndIdle(); // Just wait by the stove
            
            // Turn on the stove (simulate)
            Debug.Log($"[GOAP] {agent.name} turned on the stove to boil water.");
        }

        // Simulate waiting for it to boil
        timer += Time.deltaTime;
        if (timer > 3f) // Takes 3 seconds to boil for this prototype
        {
            Debug.Log($"[GOAP] Water is now boiling!");
            return true;
        }

        return false;
    }
}
