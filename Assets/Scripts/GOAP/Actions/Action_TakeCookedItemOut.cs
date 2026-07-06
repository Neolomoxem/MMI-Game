using UnityEngine;
using System.Linq;

public class Action_TakeCookedItemOut : GoapAction
{
    private StoveStation stove;
    private SousChefAI ai;
    private SousChefCarry carry;

    public override void Setup()
    {
        AddPrecondition("item_cooked_in_pot", true);
        AddPrecondition("hands_free", true); // Must have free hands to pull the item out!
        AddEffect("has_cooked_item", true);
        AddEffect("hands_free", false);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        stove = null;
        ai = null;
        carry = null;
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
        if (carry == null) carry = agent.GetComponent<SousChefCarry>();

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
                Debug.Log($"[GOAP] {agent.name} took the cooked item out of the pot!");
                
                var blackboard = agent.GetComponent<GoapAgent>().blackboard;
                
                // If we know what we put in, we try to get it back.
                // For the prototype, if we disabled it previously, we could re-enable it and force pickup.
                // Let's just find the item by name and pick it up
                string targetName = blackboard.ContainsKey("target_item_name") ? blackboard["target_item_name"].ToString().ToLowerInvariant() : "";
                
                var item = FindObjectsByType<Carriable>(FindObjectsSortMode.None)
                            .FirstOrDefault(c => c.name.ToLowerInvariant().Contains(targetName));
                            
                if (item != null)
                {
                    carry.ForcePickup(item.gameObject);
                    blackboard["active_item"] = item.gameObject;
                }

                // In a real game, you would instantiate the cooked version of the prefab here.
                
                return true;
            }
        }

        return false;
    }
}
