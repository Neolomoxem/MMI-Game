using UnityEngine;

public class Action_WaitUntilCooked : GoapAction
{
    private StoveStation stove;
    private SousChefAI ai;
    private float timer = 0f;

    public override void Setup()
    {
        AddPrecondition("item_in_boiling_pot", true);
        AddEffect("item_cooked_in_pot", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        stove = null;
        ai = null;
        timer = 0f;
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
            ai.StopAndIdle();
            Debug.Log($"[GOAP] {agent.name} is waiting for the item to cook in the boiling pot...");
        }

        timer += Time.deltaTime;
        if (timer > 3f)
        {
            Debug.Log($"[GOAP] Item is fully cooked in the pot!");
            return true;
        }

        return false;
    }
}
