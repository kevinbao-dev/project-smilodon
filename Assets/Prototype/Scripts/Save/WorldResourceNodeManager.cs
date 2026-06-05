using UnityEngine;
using System.Collections.Generic;

public class WorldResourceNodeManager : MonoBehaviour 
{
    private readonly Dictionary<string, ResourceNodeInteractable> nodesDict = new();
    private readonly HashSet<string> destroyedNodeIds = new();

    public bool IsDestroyed(string nodeId)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            return false;
        }

        return destroyedNodeIds.Contains(nodeId);
    }

    public void MarkDestroyed(ResourceNodeInteractable destroyedNode)
    {
        if (destroyedNode == null) return;
        if (string.IsNullOrWhiteSpace(destroyedNode.NodeId)) return;

        destroyedNodeIds.Add(destroyedNode.NodeId);
        nodesDict.Remove(destroyedNode.NodeId);
    }

    public List<string> GetSaveData()
    {
        return new List<string>(destroyedNodeIds);
    }

    public void RegisterNode(ResourceNodeInteractable node)
    {
        if (node == null) return;
        if (string.IsNullOrWhiteSpace(node.NodeId)) return;

        if (destroyedNodeIds.Contains(node.NodeId))
        {
            Destroy(node.gameObject);
            return;
        }

        nodesDict[node.NodeId] = node;
    }

    public void UnregisterNode(ResourceNodeInteractable node)
    {
        if (node == null) return;
        if (string.IsNullOrWhiteSpace(node.NodeId)) return;

        if (nodesDict.TryGetValue(node.NodeId, out ResourceNodeInteractable registeredNode))
        {
            if (registeredNode == node)
            {
                nodesDict.Remove(node.NodeId);
            }
        }
    }

    public void RemoveDestroyedNodes(List<string> destroyedIds)
    {
        if (destroyedIds == null) return;

        foreach (string id in destroyedIds)
        {
            if (string.IsNullOrWhiteSpace(id)) continue;

            destroyedNodeIds.Add(id);

            if (nodesDict.TryGetValue(id, out ResourceNodeInteractable node))
            {
                if (node != null)
                {
                    Destroy(node.gameObject);
                }

                nodesDict.Remove(id);
            }
        }
    }
}