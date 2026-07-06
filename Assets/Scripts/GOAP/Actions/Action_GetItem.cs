using UnityEngine;
using System.Linq;

public class Action_GetItem : GoapAction
{
    private GameObject targetItem;
    private SousChefAI ai;
    private SousChefCarry carry;

    public override void Setup()
    {
        AddPrecondition("hands_free", true);
        AddEffect("has_item", true);
        AddEffect("hands_free", false);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        targetItem = null;
        ai = null;
        carry = null;
    }

    public override bool CheckProceduralPrecondition(GameObject agent)
    {
        var blackboard = agent.GetComponent<GoapAgent>().blackboard;
        if (!blackboard.ContainsKey("target_item_name")) return false;

        string itemName = blackboard["target_item_name"].ToString().ToLowerInvariant();

        // Check if there is a carriable with that name
        var items = FindObjectsByType<Carriable>(FindObjectsSortMode.None)
            .Where(c => c.name.ToLowerInvariant().Contains(itemName) && !c.IsBeingCarried)
            .ToArray();

        return items.Length > 0;
    }

    public override bool Perform(GameObject agent)
    {
        if (ai == null) ai = agent.GetComponent<SousChefAI>();
        if (carry == null) carry = agent.GetComponent<SousChefCarry>();

        var blackboard = agent.GetComponent<GoapAgent>().blackboard;

        if (targetItem == null)
        {
            string itemName = blackboard.ContainsKey("target_item_name") ? blackboard["target_item_name"].ToString().ToLowerInvariant() : "";
            var items = FindObjectsByType<Carriable>(FindObjectsSortMode.None)
                .Where(c => c.name.ToLowerInvariant().Contains(itemName) && !c.IsBeingCarried)
                .ToArray();

            if (items.Length > 0)
            {
                targetItem = items[0].gameObject;
            }
            else
            {
                IsFailed = true;
                return true;
            }
        }

        // If we are already holding it, we are done
        if (carry.HeldItem != null && carry.HeldItem.gameObject == targetItem)
        {
            blackboard["active_item"] = targetItem;
            return true;
        }

        if (!IsRunning)
        {
            IsRunning = true;
            ai.GoTo(targetItem.transform.position);
        }
        else
        {
            float dist = Vector3.Distance(agent.transform.position, targetItem.transform.position);
            if (dist < 2.0f)
            {
                var carriable = targetItem.GetComponent<Carriable>();
                if (carriable != null && !carriable.IsBeingCarried)
                {
                    carry.ForcePickup(targetItem);
                    blackboard["active_item"] = targetItem;
                }
                else
                {
                    IsFailed = true;
                }
                return true;
            }
        }

        return false;
    }
}
