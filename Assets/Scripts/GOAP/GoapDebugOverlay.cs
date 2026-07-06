using UnityEngine;
using System.Linq;

public class GoapDebugOverlay : MonoBehaviour
{
    private GoapAgent[] agents;

    private void Start()
    {
        agents = FindObjectsByType<GoapAgent>(FindObjectsSortMode.None);
    }

    private void Update()
    {
        if (agents == null || agents.Length == 0)
        {
            agents = FindObjectsByType<GoapAgent>(FindObjectsSortMode.None);
        }
    }

    private void OnGUI()
    {
        if (agents == null || agents.Length == 0) return;

        GUILayout.BeginArea(new Rect(10, 10, 400, 800));

        foreach (var agent in agents)
        {
            GUILayout.BeginVertical("box");
            GUILayout.Label($"<b>GOAP Agent: {agent.gameObject.name}</b>", new GUIStyle(GUI.skin.label) { richText = true, fontSize = 14 });
            GUILayout.Label($"<b>Current Goal:</b> {agent.currentGoalStr}", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.Label($"<b>Current Action:</b> <color=yellow>{agent.currentActionStr}</color>", new GUIStyle(GUI.skin.label) { richText = true });
            
            GUILayout.Space(5);
            GUILayout.Label("<b>Plan Sequence:</b>", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.Label(string.IsNullOrEmpty(agent.planStr) ? "None" : agent.planStr);

            GUILayout.Space(5);
            if (agent.worldStateDebug != null)
            {
                foreach (var line in agent.worldStateDebug)
                {
                    GUILayout.Label(line);
                }
            }
            GUILayout.EndVertical();
            GUILayout.Space(10);
        }

        GUILayout.EndArea();
    }
}
