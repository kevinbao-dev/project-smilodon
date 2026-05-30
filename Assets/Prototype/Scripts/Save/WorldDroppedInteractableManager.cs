using UnityEngine;
using System.Collections.Generic;

public class WorldDroppedInteractableManager : MonoBehaviour
{
    [SerializeField] private int maxDroppedItems = 400;
    private readonly List<DroppedInteractable> droppedInteractables = new();
    private IReadOnlyList<DroppedInteractable> DroppedInteractables => droppedInteractables;

    public void RegisterDroppedInteractable(DroppedInteractable droppedInteractable)
    {
        if (droppedInteractable == null) return;
        if (droppedInteractables.Contains(droppedInteractable)) return;

        droppedInteractables.Add(droppedInteractable);

        while (droppedInteractables.Count > maxDroppedItems)
        {
            DroppedInteractable oldest = droppedInteractables[0];
            droppedInteractables.RemoveAt(0);

            if (oldest != null)
            {
                Destroy(oldest.gameObject);
            }
        }

    }

    public void UnregisterDroppedInteractable(DroppedInteractable droppedInteractable)
    {
        if (droppedInteractable == null) return;
        droppedInteractables.Remove(droppedInteractable);
    }

    public List<DroppedInteractableSaveData> GetSaveData()
    {
        List<DroppedInteractableSaveData> saveData = new();

        foreach (DroppedInteractable droppedInteractable in droppedInteractables)
        {
            if (droppedInteractable == null) continue;
            if (droppedInteractable.ItemId == null) continue;

            saveData.Add(new DroppedInteractableSaveData{
                itemId = droppedInteractable.ItemId,
                quantity = droppedInteractable.Quantity,
                position = new SerializableVector3(droppedInteractable.transform.position)
            });
        }

        return saveData;
    }
}