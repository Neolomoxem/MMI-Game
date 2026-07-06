using UnityEngine;

public class Action_PlacePanOnStove : GoapAction
{
    private SousChefAI ai;
    private SousChefCarry carry;
    private StoveStation stove;

    public override void Setup()
    {
        AddPrecondition("has_pan", true);
        AddEffect("pan_on_stove", true);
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
                GameObject panObject = blackboard.ContainsKey("active_pan") ? (GameObject)blackboard["active_pan"] : null;
                var pan = panObject != null ? panObject.GetComponent<Carriable>() : carry.HeldItem;

                if (pan != null)
                {
                    Debug.Log($"[GOAP] {agent.name} placed the pan on the stove.");
                    pan.PlaceInContainer(stove.transform, new Vector3(0, 0.1f, 0), Quaternion.identity, Vector3.one);
                    blackboard["active_stove"] = stove.gameObject;
                }
                return true;
            }
        }

        return false;
    }
}
