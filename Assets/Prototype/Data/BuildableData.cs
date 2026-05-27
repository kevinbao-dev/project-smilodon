using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuildableData", menuName = "Scriptable Objects/BuildableData")]
public class BuildableData : ScriptableObject
{
    [Header("Display")]
    public string displayName;
    public Sprite icon;

    [TextArea]
    public string description;

    [Header("Category")]
    public BuildCategory category;

    [Header("Placement")]
    public GameObject buildablePrefab;
    public float placementRange = 10f;
    public Vector3 placementOffset;

    [Header("Cost")]
    public List<ItemCost> costs = new();
}