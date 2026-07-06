using UnityEngine;

public class Action_MixBowl : GoapAction
{
    private SousChefAI ai;
    private float timer = 0f;

    public override void Setup()
    {
        AddPrecondition("item_in_bowl", true);
        AddEffect("mixed_item", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        ai = null;
        timer = 0f;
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
            ai.StopAndIdle();
            Debug.Log($"[GOAP] {agent.name} is mixing the bowl...");
        }

        // Simulate wait time for mixing
        timer += Time.deltaTime;
        if (timer > 2f)
        {
            Debug.Log($"[GOAP] Item is now mixed!");
            return true;
        }

        return false;
    }
}
