using UnityEngine;

public class Action_PlaceOnCuttingBoard : GoapAction
{
    private SousChefAI ai;
    private SousChefCarry carry;
    private Transform cuttingBoard;

    public override void Setup()
    {
        AddPrecondition("has_item", true);
        AddEffect("item_on_cutting_board", true);
        AddEffect("hands_free", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        ai = null;
        carry = null;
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
        if (carry == null) carry = agent.GetComponent<SousChefCarry>();

        if (cuttingBoard == null)
        {
            IsFailed = true;
            return true;
        }

        if (!IsRunning)
        {
            IsRunning = true;
            ai.GoTo(cuttingBoard.position);
        }
        else
        {
            float dist = Vector3.Distance(agent.transform.position, cuttingBoard.position);
            if (dist < 2.0f)
            {
                var blackboard = agent.GetComponent<GoapAgent>().blackboard;
                GameObject itemObject = blackboard.ContainsKey("active_item") ? (GameObject)blackboard["active_item"] : null;
                var item = itemObject != null ? itemObject.GetComponent<Carriable>() : carry.HeldItem;

                if (item != null)
                {
                    Debug.Log($"[GOAP] {agent.name} placed the item on the cutting board.");
                    item.PlaceInContainer(cuttingBoard, new Vector3(0, 0.1f, 0), Quaternion.identity, Vector3.one);
                }
                return true;
            }
        }

        return false;
    }
}
