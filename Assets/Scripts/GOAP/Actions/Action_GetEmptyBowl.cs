using UnityEngine;
using System.Linq;

public class Action_GetEmptyBowl : GoapAction
{
    private GameObject targetBowl;
    private SousChefAI ai;
    private SousChefCarry carry;

    public override void Setup()
    {
        AddPrecondition("hands_free", true);
        AddEffect("has_bowl", true);
        AddEffect("hands_free", false);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        targetBowl = null;
        ai = null;
        carry = null;
    }

    public override bool CheckProceduralPrecondition(GameObject agent)
    {
        var bowls = FindObjectsByType<Carriable>(FindObjectsSortMode.None)
                   .Where(c => c.name.ToLowerInvariant().Contains("bowl") && !c.IsBeingCarried)
                   .ToArray();
                   
        return bowls.Length > 0;
    }

    public override bool Perform(GameObject agent)
    {
        if (ai == null) ai = agent.GetComponent<SousChefAI>();
        if (carry == null) carry = agent.GetComponent<SousChefCarry>();

        if (targetBowl == null)
        {
            var bowls = FindObjectsByType<Carriable>(FindObjectsSortMode.None)
                       .Where(c => c.name.ToLowerInvariant().Contains("bowl") && !c.IsBeingCarried)
                       .ToArray();
                       
            if (bowls.Length > 0)
            {
                targetBowl = bowls[0].gameObject;
            }
            else
            {
                IsFailed = true;
                return true;
            }
        }

        if (carry.HeldItem != null && carry.HeldItem.gameObject == targetBowl)
        {
            return true;
        }

        if (!IsRunning)
        {
            IsRunning = true;
            ai.GoTo(targetBowl.transform.position);
        }
        else
        {
            float dist = Vector3.Distance(agent.transform.position, targetBowl.transform.position);
            if (dist < 2.0f)
            {
                var carriable = targetBowl.GetComponent<Carriable>();
                if (carriable != null && !carriable.IsBeingCarried)
                {
                    carry.ForcePickup(targetBowl);
                    agent.GetComponent<GoapAgent>().blackboard["active_bowl"] = targetBowl;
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
