using UnityEngine;

public class Action_PutItemInBowl : GoapAction
{
    private SousChefAI ai;

    public override void Setup()
    {
        AddPrecondition("has_item", true);
        AddEffect("item_in_bowl", true);
        AddEffect("hands_free", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        ai = null;
    }

    public override bool CheckProceduralPrecondition(GameObject agent)
    {
        var blackboard = agent.GetComponent<GoapAgent>().blackboard;
        return blackboard.ContainsKey("active_bowl") || GameObject.Find("Mixing_Bowl") != null;
    }

    public override bool Perform(GameObject agent)
    {
        if (ai == null) ai = agent.GetComponent<SousChefAI>();

        var blackboard = agent.GetComponent<GoapAgent>().blackboard;
        GameObject bowl = blackboard.ContainsKey("active_bowl") ? blackboard["active_bowl"] as GameObject : GameObject.Find("Mixing_Bowl");

        if (bowl == null)
        {
            IsFailed = true;
            return true;
        }

        if (!IsRunning)
        {
            IsRunning = true;
            ai.GoTo(bowl.transform.position);
        }
        else
        {
            float dist = Vector3.Distance(agent.transform.position, bowl.transform.position);
            if (dist < 2.0f)
            {
                Debug.Log($"[GOAP] {agent.name} placed the item into the mixing bowl.");
                return true;
            }
        }

        return false;
    }
}
