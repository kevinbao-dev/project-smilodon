using UnityEngine;
using System.Collections.Generic;

public class WorldCollectableInteractableManager : MonoBehaviour 
{
    private readonly Dictionary<string, CollectableInteractable> collectablesDict = new();
    private readonly HashSet<string> collectedIds = new();

    public bool IsCollected(string collectableId)
    {
        if (string.IsNullOrWhiteSpace(collectableId))
        {
            return false;
        }

        return collectedIds.Contains(collectableId);
    }

    public void MarkCollected(CollectableInteractable collected)
    {
        if (collected == null) return;
        if (string.IsNullOrWhiteSpace(collected.ItemId)) return;

        collectedIds.Add(collected.ItemId);
        collectablesDict.Remove(collected.ItemId);
    }

    public List<string> GetSaveData()
    {
        return new List<string>(collectedIds);
    }

    public void RegisterCollectable(CollectableInteractable collectable)
    {
        if (collectable == null) return;
        if (string.IsNullOrWhiteSpace(collectable.ItemId)) return;

        if (collectedIds.Contains(collectable.ItemId))
        {
            // Change Destroy to SetActive(false) so it can be safely returned to the pool later
            Debug.Log($"collectable {collectable.ItemId} found in collected list! Deactivating.");
            collectable.gameObject.SetActive(false);
            return;
        }

        collectablesDict[collectable.ItemId] = collectable;
    }

    public void UnregisterCollectable(CollectableInteractable collectable)
    {
        if (collectable == null) return;
        if (string.IsNullOrWhiteSpace(collectable.ItemId)) return;

        if (collectablesDict.TryGetValue(collectable.ItemId, out CollectableInteractable registeredCollectable))
        {
            if (registeredCollectable == collectable)
            {
                collectablesDict.Remove(collectable.ItemId);
            }
        }
    }

    public void RemoveCollected(List<string> previouslyCollectedIds)
    {
        if (previouslyCollectedIds == null) return;

        foreach (string id in previouslyCollectedIds)
        {
            if (string.IsNullOrWhiteSpace(id)) continue;

            collectedIds.Add(id);

            if (collectablesDict.TryGetValue(id, out CollectableInteractable collectable))
            {
                if (collectable != null)
                {
                    Destroy(collectable.gameObject);
                }

                collectablesDict.Remove(id);
            }
        }
    }
}