using UnityEngine;
using System.Collections.Generic;

public class WorldCollectableInteractableManager : MonoBehaviour 
{
    private readonly Dictionary <string, CollectableInteractable> collectablesDict = new();
    private readonly HashSet<string> collectedIds = new();

    public void MarkCollected(CollectableInteractable collected)
    {
        if (collected == null) return;
        if (string.IsNullOrWhiteSpace(collected.ItemId)) return;

        collectedIds.Add(collected.ItemId);
    }

    public List<string> GetSaveData()
    {
        return new List<string>(collectedIds);
    }

    public void RegisterCollectable(CollectableInteractable collectable)
    {
        if (collectable == null) return;
        if (string.IsNullOrWhiteSpace(collectable.ItemId)) return;

        collectablesDict[collectable.ItemId] = collectable;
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