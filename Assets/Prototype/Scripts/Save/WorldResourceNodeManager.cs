using UnityEngine;
using System.Collections.Generic;

public class WorldResourceNodeManager : MonoBehaviour 
{
    private readonly Dictionary <string, ResourceNodeInteractable> nodesDict = new();
    private readonly HashSet<string> destroyedNodeIds = new();

    public void MarkDestroyed(ResourceNodeInteractable destroyedNode)
    {
        if (destroyedNode == null) return;
        if (string.IsNullOrWhiteSpace(destroyedNode.NodeId)) return;

        destroyedNodeIds.Add(destroyedNode.NodeId);
    }

    public List<string> GetSaveData()
    {
        return new List<string>(destroyedNodeIds);
    }

    public void RegisterNode(ResourceNodeInteractable node)
    {
        if (node == null) return;
        if (string.IsNullOrWhiteSpace(node.NodeId)) return;

        nodesDict[node.NodeId] = node;
    }

    public void RemoveDestroyedNodes(List<string> destroyedIds)
    {
        if (destroyedIds == null) return;

        foreach (string id in destroyedIds)
        {
            Debug.Log($"Trying to remove node with id {id}");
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