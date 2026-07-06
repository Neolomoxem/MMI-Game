using UnityEngine;
using System.Linq;

public class Action_PlacePotOnStove : GoapAction
{
    private SousChefAI ai;
    private SousChefCarry carry;
    private StoveStation stove;

    public override void Setup()
    {
        AddPrecondition("has_pot", true);
        AddEffect("pot_on_stove", true);
        AddEffect("hands_free", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        ai = null;
        carry = null;
        stove = FindAnyObjectByType<StoveStation>();
    }

    public override bool CheckProceduralPrecondition(GameObject agent)
    {
        return FindAnyObjectByType<StoveStation>() != null;
    }

    public override bool Perform(GameObject agent)
    {
        if (ai == null) ai = agent.GetComponent<SousChefAI>();
        if (carry == null) carry = agent.GetComponent<SousChefCarry>();

        if (stove == null)
        {
            IsFailed = true;
            return true;
        }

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
                var blackboard = agent.GetComponent<GoapAgent>().blackboard;
                GameObject potObject = blackboard.ContainsKey("active_pot") ? (GameObject)blackboard["active_pot"] : null;
                var pot = potObject != null ? potObject.GetComponent<Carriable>() : carry.HeldItem;

                if (pot != null)
                {
                    // Place the pot on the stove
                    Debug.Log($"[GOAP] {agent.name} placed the pot on the stove.");
                    pot.PlaceInContainer(stove.transform, new Vector3(0, 0.1f, 0), Quaternion.identity, Vector3.one);
                    blackboard["active_stove"] = stove.gameObject;
                }
                return true;
            }
        }

        return false;
    }
}
