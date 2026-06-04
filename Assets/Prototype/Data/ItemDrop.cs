using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class ItemDrop
{
    public ItemData itemData;
    public int minQuantity = 1;
    public int maxQuantity = 1;

    [Range(0f, 1f)]
    public float dropChance = 1f;
}

