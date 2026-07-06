using UnityEngine;

public class Action_DropItem : GoapAction
{
    private SousChefAI ai;
    private SousChefCarry carry;

    public override void Setup()
    {
        // This action frees the hands.
        AddEffect("hands_free", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        ai = null;
        carry = null;
    }

    public override bool CheckProceduralPrecondition(GameObject agent)
    {
        // We can only drop something if we are actually holding something
        var carry = agent.GetComponent<SousChefCarry>();
        return carry != null && carry.HeldItem != null;
    }

    public override bool Perform(GameObject agent)
    {
        if (ai == null) ai = agent.GetComponent<SousChefAI>();
        if (carry == null) carry = agent.GetComponent<SousChefCarry>();

        if (carry.HeldItem == null)
        {
            // Already free
            return true;
        }

        if (!IsRunning)
        {
            IsRunning = true;
            
            carry.ForceDrop();
            
            Debug.Log($"[GOAP] {agent.name} dropped the item to free its hands.");
            return true;
        }

        return true;
    }
}
