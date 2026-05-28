using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public class BuildableDisplayUI : MonoBehaviour
{   
    [SerializeField] private GameObject backgroundRoot;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private List<ItemTransactionSlotUI> costSlotUis;
    [SerializeField] private InventoryContainer playerInventory;

    public void SetBuildable(BuildableData buildable)
    {
        if (buildable == null)
        {
            Clear();
            return;
        }

        if (backgroundRoot != null) backgroundRoot.SetActive(true);
        iconImage.enabled = buildable.icon != null;
        iconImage.sprite = buildable.icon;
        nameText.text = buildable.displayName;
        descriptionText.text = buildable.description;

        for (int i = 0; i < costSlotUis.Count; i++)
        {
            if (i < buildable.costs.Count)
                costSlotUis[i].SetCost(buildable.costs[i], playerInventory);
            else
                costSlotUis[i].Clear();
        }
    }

    public void Clear()
    {
        if (backgroundRoot != null) backgroundRoot.SetActive(false);

        iconImage.enabled = false;
        iconImage.sprite = null;
        nameText.text = "";
        descriptionText.text = "";

        foreach (var slot in costSlotUis)
            slot.Clear();
    }
}