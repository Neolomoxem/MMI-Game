using System.Collections.Generic;
using UnityEngine;

public class GoapPlanner
{
    private class Node
    {
        public Node parent;
        public float runningCost;
        public GoapState state;
        public GoapAction action;

        public Node(Node parent, float runningCost, GoapState state, GoapAction action)
        {
            this.parent = parent;
            this.runningCost = runningCost;
            this.state = state;
            this.action = action;
        }
    }

    public Queue<GoapAction> Plan(GameObject agent, HashSet<GoapAction> availableActions, GoapState worldState, GoapState goal)
    {
        // Reset the actions
        foreach (GoapAction a in availableActions)
        {
            a.ResetAction();
        }

        // Check what actions are even procedurally possible
        HashSet<GoapAction> usableActions = new HashSet<GoapAction>();
        foreach (GoapAction a in availableActions)
        {
            if (a.CheckProceduralPrecondition(agent))
            {
                usableActions.Add(a);
            }
        }

        // Build the graph backwards from goal to start? 
        // Or forwards from current state to goal state?
        // Let's do forwards from current state to goal state for simpler procedural logic.
        List<Node> leaves = new List<Node>();
        Node start = new Node(null, 0f, worldState.Clone(), null);

        bool success = BuildGraph(start, leaves, usableActions, goal);

        if (!success)
        {
            Debug.Log("[GoapPlanner] No plan found.");
            return null;
        }

        // Get the cheapest leaf
        Node cheapest = null;
        foreach (Node leaf in leaves)
        {
            if (cheapest == null || leaf.runningCost < cheapest.runningCost)
            {
                cheapest = leaf;
            }
        }

        // Trace back the path
        List<GoapAction> result = new List<GoapAction>();
        Node n = cheapest;
        while (n != null)
        {
            if (n.action != null)
            {
                result.Insert(0, n.action); // insert at front
            }
            n = n.parent;
        }

        Queue<GoapAction> queue = new Queue<GoapAction>();
        foreach (GoapAction a in result)
        {
            queue.Enqueue(a);
        }

        return queue;
    }

    public Queue<GoapAction> PlanAsync(HashSet<GoapAction> usableActions, GoapState worldState, GoapState goal)
    {
        List<Node> leaves = new List<Node>();
        Node start = new Node(null, 0f, worldState.Clone(), null);

        bool success = BuildGraph(start, leaves, usableActions, goal);

        if (!success)
        {
            Debug.Log("[GoapPlanner] No plan found.");
            return null;
        }

        // Get the cheapest leaf
        Node cheapest = null;
        foreach (Node leaf in leaves)
        {
            if (cheapest == null || leaf.runningCost < cheapest.runningCost)
            {
                cheapest = leaf;
            }
        }

        // Trace back the path
        List<GoapAction> result = new List<GoapAction>();
        Node n = cheapest;
        while (n != null)
        {
            if (n.action != null)
            {
                result.Insert(0, n.action); // insert at front
            }
            n = n.parent;
        }

        Queue<GoapAction> queue = new Queue<GoapAction>();
        foreach (GoapAction a in result)
        {
            queue.Enqueue(a);
        }

        return queue;
    }

    private bool BuildGraph(Node parent, List<Node> leaves, HashSet<GoapAction> usableActions, GoapState goal)
    {
        bool foundOne = false;

        foreach (GoapAction action in usableActions)
        {
            // If the parent state satisfies the action's preconditions...
            if (parent.state.HasSubset(action.Preconditions))
            {
                // Apply the action's effects to a new state
                GoapState currentState = parent.state.Clone();
                currentState.Apply(action.Effects);

                Node node = new Node(parent, parent.runningCost + action.Cost, currentState, action);

                // Have we reached the goal?
                if (currentState.HasSubset(goal))
                {
                    leaves.Add(node);
                    foundOne = true;
                }
                else
                {
                    // Filter out the action we just used so we don't loop endlessly
                    HashSet<GoapAction> subset = new HashSet<GoapAction>(usableActions);
                    subset.Remove(action);

                    bool found = BuildGraph(node, leaves, subset, goal);
                    if (found)
                    {
                        foundOne = true;
                    }
                }
            }
        }
        return foundOne;
    }
}
