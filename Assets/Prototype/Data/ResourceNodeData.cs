using UnityEngine;
using System;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Scriptable Objects/Resource Node Data")]
public class ResourceNodeData : ScriptableObject
{
    public string resourceName;
    public ItemType requiredType;
    public int durability = 100;
    public List<ItemDrop> drops;
}