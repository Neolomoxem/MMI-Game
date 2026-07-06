using UnityEngine;

public class Action_ChopItem : GoapAction
{
    private SousChefAI ai;
    private Transform cuttingBoard;
    private float timer = 0f;

    public override void Setup()
    {
        AddPrecondition("item_on_cutting_board", true);
        AddEffect("chopped_item", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        ai = null;
        timer = 0f;
        var cb = GameObject.Find("Cutting_Board") ?? GameObject.Find("CuttingBoard");
        if (cb != null) cuttingBoard = cb.transform;
    }

    public override bool CheckProceduralPrecondition(GameObject agent)
    {
        return GameObject.Find("Cutting_Board") != null || GameObject.Find("CuttingBoard") != null;
    }

    public override bool Perform(GameObject agent)
    {
        if (ai == null) ai = agent.GetComponent<SousChefAI>();

        if (cuttingBoard == null)
        {
            IsFailed = true;
            return true;
        }

        if (!IsRunning)
        {
            IsRunning = true;
            ai.StopAndIdle(); // Wait by the board
            Debug.Log($"[GOAP] {agent.name} is chopping the item...");
        }

        // Simulate wait time for chopping
        timer += Time.deltaTime;
        if (timer > 2f)
        {
            Debug.Log($"[GOAP] Item is now chopped!");
            return true;
        }

        return false;
    }
}
