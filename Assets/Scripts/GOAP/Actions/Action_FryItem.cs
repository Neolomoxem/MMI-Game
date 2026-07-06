using UnityEngine;

public class Action_FryItem : GoapAction
{
    private StoveStation stove;
    private SousChefAI ai;

    public override void Setup()
    {
        AddPrecondition("pan_hot", true);
        AddEffect("fried_item", true);
        AddEffect("hands_free", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        stove = null; // Get it from blackboard
        ai = null;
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
            ai.GoTo(stove.transform.position);
        }
        else
        {
            float dist = Vector3.Distance(agent.transform.position, stove.transform.position);
            if (dist < 2.0f)
            {
                Debug.Log($"[GOAP] {agent.name} put the item in the hot pan. It is now fried!");
                return true;
            }
        }

        return false;
    }
}
