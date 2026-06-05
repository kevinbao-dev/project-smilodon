using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuildableData", menuName = "Scriptable Objects/BuildableData")]
public class BuildableData : ScriptableObject
{
    [Header("Config")]
    public string buildableId;
    public bool isSnappable;
    public int maxHealth = 100;
    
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

    [Header("Placement Settings")]
    public Vector3 overlapBoxHalfExtents = new Vector3(0.1f, 0.1f, 0.1f);
    public float overlapCheckYOffset = 0.25f;
    public float snapOutwardOffset = 0f;
    public float snapSearchRadius = 0.35f;
    public Vector3 previewRotationOffset = new Vector3(0f, 0f, 0f);
    public float previewSurfaceOffset = 0.5f;
}