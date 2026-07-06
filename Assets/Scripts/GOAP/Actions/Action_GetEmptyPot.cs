using UnityEngine;
using System.Linq;

public class Action_GetEmptyPot : GoapAction
{
    private GameObject targetPot;
    private SousChefAI ai;
    private SousChefCarry carry;

    public override void Setup()
    {
        AddPrecondition("hands_free", true);
        AddEffect("has_pot", true);
        AddEffect("hands_free", false);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        targetPot = null;
        ai = null;
        carry = null;
    }

    public override bool CheckProceduralPrecondition(GameObject agent)
    {
        // Fail condition: if there is no empty pot available, this action cannot be used!
        // We find all objects named "Pot" and ensure one is not currently carried
        var pots = FindObjectsByType<Carriable>(FindObjectsSortMode.None)
                   .Where(c => c.name.Contains("Pot") && !c.IsBeingCarried)
                   .ToArray();
                   
        if (pots.Length == 0)
        {
            Debug.Log("[GOAP] CheckProceduralPrecondition FAILED for Action_GetEmptyPot: No empty pot available!");
            return false;
        }
        
        // Pick the closest one (for procedural check we just need one)
        targetPot = pots[0].gameObject;
        return targetPot != null;
    }

    public override bool Perform(GameObject agent)
    {
        if (ai == null) ai = agent.GetComponent<SousChefAI>();
        if (carry == null) carry = agent.GetComponent<SousChefCarry>();

        if (targetPot == null)
        {
            var pots = FindObjectsByType<Carriable>(FindObjectsSortMode.None)
                       .Where(c => c.name.Contains("Pot") && !c.IsBeingCarried)
                       .ToArray();
                       
            if (pots.Length > 0)
            {
                targetPot = pots[0].gameObject;
            }
            else
            {
                IsFailed = true;
                return true;
            }
        }

        // If we already have a pot, we're done
        if (carry.HeldItem != null && carry.HeldItem.name.Contains("Pot"))
        {
            return true;
        }

        if (!IsRunning)
        {
            IsRunning = true;
            ai.GoTo(targetPot.transform.position);
        }
        else
        {
            float dist = Vector3.Distance(agent.transform.position, targetPot.transform.position);
            if (dist < 2.0f)
            {
                // We are close enough to pick it up
                var carriable = targetPot.GetComponent<Carriable>();
                if (carriable != null && !carriable.IsBeingCarried)
                {
                    carry.ForcePickup(targetPot);
                    agent.GetComponent<GoapAgent>().blackboard["active_pot"] = targetPot;
                }
                else
                {
                    // Someone else took it!
                    IsFailed = true;
                }
                return true;
            }
        }

        return false;
    }
}
