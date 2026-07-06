using UnityEngine;

public class Action_FillPot : GoapAction
{
    private SousChefAI ai;
    private SousChefCarry carry;
    private Transform sinkLocation;

    public override void Setup()
    {
        AddPrecondition("has_pot", true);
        AddEffect("pot_has_water", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        ai = null;
        carry = null;
        
        var sink = GameObject.Find("WaterOutlet") ?? GameObject.Find("Sink");
        if (sink != null)
            sinkLocation = sink.transform;
    }

    public override bool CheckProceduralPrecondition(GameObject agent)
    {
        return GameObject.Find("WaterOutlet") != null || GameObject.Find("Sink") != null;
    }

    public override bool Perform(GameObject agent)
    {
        if (ai == null) ai = agent.GetComponent<SousChefAI>();
        if (carry == null) carry = agent.GetComponent<SousChefCarry>();

        if (sinkLocation == null)
        {
            IsFailed = true;
            return true;
        }

        if (!IsRunning)
        {
            IsRunning = true;
            ai.GoTo(sinkLocation.position);
        }
        else
        {
            float dist = Vector3.Distance(agent.transform.position, sinkLocation.position);
            if (dist < 2.0f)
            {
                // Fill the pot!
                Debug.Log($"[GOAP] {agent.name} filled the pot with water at the sink.");
                
                // In a full implementation, we'd add a "Water" object to the Pot container here.
                var pot = carry.HeldItem;
                if (pot != null)
                {
                    // Maybe visually change the pot or add a child object representing water
                }
                
                return true;
            }
        }

        return false;
    }
}
