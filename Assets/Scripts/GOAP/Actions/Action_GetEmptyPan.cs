using UnityEngine;
using System.Linq;

public class Action_GetEmptyPan : GoapAction
{
    private GameObject targetPan;
    private SousChefAI ai;
    private SousChefCarry carry;

    public override void Setup()
    {
        AddPrecondition("hands_free", true);
        AddEffect("has_pan", true);
        AddEffect("hands_free", false);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        targetPan = null;
        ai = null;
        carry = null;
    }

    public override bool CheckProceduralPrecondition(GameObject agent)
    {
        var pans = FindObjectsByType<Carriable>(FindObjectsSortMode.None)
                   .Where(c => c.name.ToLowerInvariant().Contains("pan") && !c.IsBeingCarried)
                   .ToArray();
                   
        return pans.Length > 0;
    }

    public override bool Perform(GameObject agent)
    {
        if (ai == null) ai = agent.GetComponent<SousChefAI>();
        if (carry == null) carry = agent.GetComponent<SousChefCarry>();

        if (targetPan == null)
        {
            var pans = FindObjectsByType<Carriable>(FindObjectsSortMode.None)
                       .Where(c => c.name.ToLowerInvariant().Contains("pan") && !c.IsBeingCarried)
                       .ToArray();
                       
            if (pans.Length > 0)
            {
                targetPan = pans[0].gameObject;
            }
            else
            {
                IsFailed = true;
                return true;
            }
        }

        if (carry.HeldItem != null && carry.HeldItem.gameObject == targetPan)
        {
            return true;
        }

        if (!IsRunning)
        {
            IsRunning = true;
            ai.GoTo(targetPan.transform.position);
        }
        else
        {
            float dist = Vector3.Distance(agent.transform.position, targetPan.transform.position);
            if (dist < 2.0f)
            {
                var carriable = targetPan.GetComponent<Carriable>();
                if (carriable != null && !carriable.IsBeingCarried)
                {
                    carry.ForcePickup(targetPan);
                    agent.GetComponent<GoapAgent>().blackboard["active_pan"] = targetPan;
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
