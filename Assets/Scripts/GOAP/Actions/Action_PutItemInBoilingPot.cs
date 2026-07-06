using UnityEngine;

public class Action_PutItemInBoilingPot : GoapAction
{
    private StoveStation stove;
    private SousChefAI ai;
    private SousChefCarry carry;

    public override void Setup()
    {
        AddPrecondition("has_item", true);
        AddPrecondition("pot_boiling", true);
        AddEffect("item_in_boiling_pot", true);
        AddEffect("hands_free", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        stove = null; // Get it from blackboard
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
                Debug.Log($"[GOAP] {agent.name} put the item in the boiling pot.");
                
                // Drop the item into the pot
                carry.ForceDrop();
                // (In a real game, parent the item to the pot or disable its renderer and start a cooking timer on the pot)
                
                return true;
            }
        }

        return false;
    }
}
