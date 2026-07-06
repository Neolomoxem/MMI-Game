using UnityEngine;

public class Action_HeatPan : GoapAction
{
    private StoveStation stove;
    private SousChefAI ai;
    private float timer = 0f;

    public override void Setup()
    {
        AddPrecondition("pan_on_stove", true);
        AddEffect("pan_hot", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        timer = 0f;
        ai = null;
        stove = null;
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
            Debug.Log($"[GOAP] {agent.name} turned on the stove to heat the pan.");
        }

        timer += Time.deltaTime;
        if (timer > 2f)
        {
            Debug.Log($"[GOAP] Pan is now hot!");
            return true;
        }

        return false;
    }
}
