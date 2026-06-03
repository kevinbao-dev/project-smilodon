using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class ItemTransactionPanelUI : MonoBehaviour
{
    [SerializeField] private Transform transactionPanelParent;
    [SerializeField] private ItemTransactionRowUI transactionRowPrefab;

    [SerializeField] private Image selectedOutputIconImage;
    [SerializeField] private TMP_Text selectedOutputNameText;
    [SerializeField] private TMP_Text selectedOutputDescriptiontext;
    [SerializeField] private TMP_Text selectedOutputQuantityText;
    [SerializeField] private List<ItemTransactionSlotUI> costSlotUis;
    [SerializeField] private Button confirmButton;
    [SerializeField] private TMP_Text confirmButtonText;
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private PlayerDiscoveryController discoveryController;

    private int selectedIndex = -1;
    private ItemTransactionData selectedTransaction;


    private ItemTransactionSystem transactionSystem;
    private List<ItemTransactionData> transactions = new();
    private readonly List<ItemTransactionRowUI> rowUis = new();

    public event Action<ItemTransactionData> OnTransactionSelected;

    public void Bind(ItemTransactionSystem system)
    {
        transactionSystem = system;
        
        RefreshTransactions();

        confirmButton.onClick.RemoveListener(HandleConfirmClicked);
        confirmButton.onClick.AddListener(HandleConfirmClicked);

        ClearSelectedTransaction();

        Refresh();
    }

    private void RefreshTransactions()
    {
        if (transactionSystem == null)
        {
            transactions = new List<ItemTransactionData>();
            return;
        }

        List<ItemTransactionData> allTransactions = transactionSystem.GetAvailableTransactions();

        if (discoveryController != null)
        {
            transactions = discoveryController.GetUnlockedTransactions(allTransactions);
        }
        else
        {
            transactions = allTransactions;
        }
    }

    private void OnEnable()
    {
        if (playerInventory != null)
        {
            playerInventory.OnInventoryUpdated += HandleInventoryUpdated;
        }

        if (discoveryController != null)
        {
            discoveryController.OnDiscoveryChanged += HandleDiscoveryChanged;
        }
    }

    private void OnDisable()
    {
        if (playerInventory != null)
        {
            playerInventory.OnInventoryUpdated -= HandleInventoryUpdated;
        }

        if (discoveryController != null)
        {
            discoveryController.OnDiscoveryChanged -= HandleDiscoveryChanged;
        }
    }

    private void HandleDiscoveryChanged()
    {
        RefreshTransactions();
        ClearSelectedTransaction();
        Refresh();
    }

    private void HandleInventoryUpdated()
    {
        if (selectedTransaction == null) return;
        UpdateSelectedDetails();
    }

    public void Refresh()
    {
        ClearRows();

        for (int i = 0; i < transactions.Count; i++)
        {
            ItemTransactionRowUI row = Instantiate(transactionRowPrefab, transactionPanelParent);
            row.Initialize(i);
            row.SetTransaction(transactions[i]);

            row.OnTransactionClicked += HandleTransactionClicked;
            row.OnTransactionHoveredChanged += HandleTransactionHoveredChanged;

            rowUis.Add(row);
        }
    }

    private void HandleTransactionClicked(int index, PointerEventData.InputButton button)
    {
        if (button != PointerEventData.InputButton.Left) return;
        if(index < 0 || index >= transactions.Count) return;

        if (selectedIndex == index)
        {
            ClearSelectedTransaction();
        }
        else
        {
            selectedIndex = index;
            selectedTransaction = transactions[index];  
            UpdateSelectedDetails();
        }

        UpdateRowSelection();
        UpdateConfirmButtonState();

    }

    private void HandleConfirmClicked()
    {   
        if (selectedTransaction == null)
        {
            return;
        }

        if (transactionSystem == null || playerInventory == null)
        {
            return;
        }

        if (!transactionSystem.CanAffordTransaction(playerInventory, selectedTransaction))
        {
            UpdateConfirmButtonState();
            return;
        }

        OnTransactionSelected?.Invoke(selectedTransaction);

        UpdateConfirmButtonState();
    }

    private void UpdateSelectedDetails()
    {
        selectedOutputIconImage.enabled = true;
        selectedOutputIconImage.sprite = selectedTransaction.outputItem.icon;

        selectedOutputNameText.text = selectedTransaction.outputItem.itemName;
        selectedOutputDescriptiontext.text = selectedTransaction.outputItem.description;
        selectedOutputQuantityText.text = selectedTransaction.outputQuantity > 1
            ? selectedTransaction.outputQuantity.ToString()
            : "";
        
        for (int i = 0; i < costSlotUis.Count; i++)
        {
            if (i < selectedTransaction.costs.Count)
            {
                costSlotUis[i].SetCost(selectedTransaction.costs[i], playerInventory);
            }
            else
            {
                costSlotUis[i].Clear();
            }
        }

        UpdateConfirmButtonState();
    }

    private void UpdateRowSelection()
    {
        for (int i = 0; i < rowUis.Count; i++)
        {
            rowUis[i].SetSelected(i == selectedIndex);
        }
    }

    private void ClearSelectedTransaction()
    {
        selectedIndex = -1;
        selectedTransaction = null; 
        selectedOutputIconImage.enabled = false;
        selectedOutputNameText.text = "";
        selectedOutputDescriptiontext.text = "";
        selectedOutputQuantityText.text = "";

        foreach (ItemTransactionSlotUI slot in costSlotUis)
        {
            slot.Clear();
        }

        UpdateConfirmButtonState();

    }

    private void HandleTransactionHoveredChanged(int index, bool isHovered)
    {
        int hoveredIndex = isHovered ? index : -1;

        for (int i = 0; i < rowUis.Count; i++)
        {
            rowUis[i].SetHovered(i == hoveredIndex);
        }
    }

    private void ClearRows()
    {
        foreach (ItemTransactionRowUI row in rowUis)
        {
            if (row != null)
            {
                Destroy(row.gameObject);
            }
        }

        rowUis.Clear();
    }

    public void SetHovered(int index)
    {
        for (int i = 0; i < rowUis.Count; i++)
        {
            rowUis[i].SetHovered(i == index);
        }
    }

    private void UpdateConfirmButtonState()
    {
        bool hasSelectedTransaction = (selectedTransaction != null);
        bool canAfford = hasSelectedTransaction && transactionSystem.CanAffordTransaction(playerInventory, selectedTransaction);
        confirmButton.interactable = canAfford;
    }


}