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
        if (destroyedNodeIds.Contains(nodeId)) Debug.Log($"IsDestroyed: id={nodeId}, result={destroyedNodeIds.Contains(nodeId)}");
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
            // Change Destroy to SetActive(false)
            Debug.Log($"Node {node.NodeId} found in destroyed list! Deactivating.");
            node.gameObject.SetActive(false);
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
        }
    }
}