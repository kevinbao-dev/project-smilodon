using UnityEngine;
using System;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Items/Item Transaction")]
public class ItemTransactionData : ScriptableObject
{
    public string displayName;
    public List<ItemCost> costs;
    public ItemData outputItem;
    public int outputQuantity;
}