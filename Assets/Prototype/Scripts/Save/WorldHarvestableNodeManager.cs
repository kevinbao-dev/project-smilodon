using UnityEngine;
using System.Collections.Generic;
using System;

public class WorldHarvestableNodeManager : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private WorldTimeManager timeManager; // NEW

    private readonly Dictionary<string, HarvestableInteractable> nodesDict = new();
    private readonly HashSet<string> destroyedNodeIds = new();
    
    // Now stores float (Absolute In-Game Hours) instead of long (Unix time)
    private readonly Dictionary<string, float> harvestTimestamps = new();

    public float GetAbsoluteCurrentTime()
    {
        if (timeManager == null) return 0f;
        return (timeManager.CurrentDay * 24f) + timeManager.CurrentTime;
    }

    public bool IsDestroyed(string nodeId)
    {
        if (string.IsNullOrWhiteSpace(nodeId)) return false;
        return destroyedNodeIds.Contains(nodeId);
    }

    public float GetLastHarvestTime(string nodeId)
    {
        if (string.IsNullOrWhiteSpace(nodeId)) return 0f;
        return harvestTimestamps.TryGetValue(nodeId, out float timestamp) ? timestamp : 0f;
    }

    public void MarkHarvested(HarvestableInteractable harvestedNode)
    {
        if (harvestedNode == null || string.IsNullOrWhiteSpace(harvestedNode.NodeId)) return;
        harvestTimestamps[harvestedNode.NodeId] = GetAbsoluteCurrentTime();
    }

    public void MarkDestroyed(HarvestableInteractable destroyedNode)
    {
        if (destroyedNode == null || string.IsNullOrWhiteSpace(destroyedNode.NodeId)) return;

        destroyedNodeIds.Add(destroyedNode.NodeId);
        harvestTimestamps.Remove(destroyedNode.NodeId);
        nodesDict.Remove(destroyedNode.NodeId);
    }

    public void RegisterNode(HarvestableInteractable node)
    {
        if (node == null || string.IsNullOrWhiteSpace(node.NodeId)) return;

        if (destroyedNodeIds.Contains(node.NodeId))
        {
            node.gameObject.SetActive(false);
            return;
        }

        nodesDict[node.NodeId] = node;
    }

    public void UnregisterNode(HarvestableInteractable node)
    {
        if (node == null || string.IsNullOrWhiteSpace(node.NodeId)) return;

        if (nodesDict.TryGetValue(node.NodeId, out HarvestableInteractable registeredNode))
        {
            if (registeredNode == node) nodesDict.Remove(node.NodeId);
        }
    }

    // Save Data Structs
    [Serializable]
    public struct HarvestData
    {
        public string nodeId;
        public float absoluteHarvestHour; // Changed from long timestamp
    }

    public List<string> GetDestroyedSaveData() => new List<string>(destroyedNodeIds);
    
    public List<HarvestData> GetHarvestSaveData()
    {
        List<HarvestData> data = new List<HarvestData>();
        foreach (var kvp in harvestTimestamps)
        {
            data.Add(new HarvestData { nodeId = kvp.Key, absoluteHarvestHour = kvp.Value });
        }
        return data;
    }

    public void LoadSaveData(List<string> destroyedIds, List<HarvestData> harvests)
    {
        if (destroyedIds != null)
        {
            foreach (string id in destroyedIds) destroyedNodeIds.Add(id);
        }
        
        if (harvests != null)
        {
            foreach (var data in harvests) harvestTimestamps[data.nodeId] = data.absoluteHarvestHour;
        }
    }
}