using UnityEngine;

public class Action_WashItem : GoapAction
{
    private SousChefAI ai;
    private Transform sinkLocation;
    private float timer = 0f;

    public override void Setup()
    {
        AddPrecondition("has_item", true);
        AddEffect("washed_item", true);
        Cost = 1f;
    }

    public override void ResetAction()
    {
        base.ResetAction();
        ai = null;
        timer = 0f;
        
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
                if (timer == 0f)
                {
                    Debug.Log($"[GOAP] {agent.name} is washing the item at the sink...");
                }
                
                timer += Time.deltaTime;
                if (timer > 2f)
                {
                    Debug.Log($"[GOAP] Item is now washed!");
                    return true;
                }
            }
        }

        return false;
    }
}
