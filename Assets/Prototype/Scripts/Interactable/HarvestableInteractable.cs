using UnityEngine;
using System;

public class HarvestableInteractable : Interactable, IPrimaryActionTarget
{
    [SerializeField] private string nodeId;

    [Header("Harvest Data")]
    [SerializeField] private ResourceNodeData harvestData; 
    
    [Tooltip("Regen time in In-Game Hours (e.g., 24 for 1 full day)")]
    [SerializeField] private float regenDurationInGameHours = 24f; // NEW

    [Header("Visuals")]
    [SerializeField] private GameObject readyVisuals;
    [SerializeField] private GameObject emptyVisuals;

    [Header("Loot & Systems")]
    [SerializeField] private ItemDropper itemDropper;
    [SerializeField] private WorldHarvestableNodeManager worldHarvestableManager;

    private int currentDurability;
    private bool isDestroyed;
    private bool isReadyToHarvest;

    public string NodeId => nodeId;

    private void Awake()
    {
        if (itemDropper == null) itemDropper = GetComponent<ItemDropper>();
        if (worldHarvestableManager == null) worldHarvestableManager = FindAnyObjectByType<WorldHarvestableNodeManager>();
        
        if (harvestData != null) currentDurability = harvestData.durability;
    }

    public void InitializeRuntimeNode(string generatedNodeId)
    {
        if (worldHarvestableManager != null && !string.IsNullOrEmpty(nodeId))
        {
            worldHarvestableManager.UnregisterNode(this);
        }

        if (!string.IsNullOrWhiteSpace(generatedNodeId)) nodeId = generatedNodeId;
        
        if (harvestData != null) currentDurability = harvestData.durability;
        isDestroyed = false;

        GetComponent<Collider>().enabled = true;
        
        worldHarvestableManager.RegisterNode(this);
        ResolveHarvestState();
    }

    private void ResolveHarvestState()
    {
        float lastHarvest = worldHarvestableManager.GetLastHarvestTime(nodeId);
        
        if (lastHarvest <= 0f) // Never harvested
        {
            SetReadyState(true);
            return;
        }

        float currentTime = worldHarvestableManager.GetAbsoluteCurrentTime();
        
        if (currentTime - lastHarvest >= regenDurationInGameHours)
        {
            SetReadyState(true);
        }
        else
        {
            SetReadyState(false);
        }
    }

    private void SetReadyState(bool ready)
    {
        isReadyToHarvest = ready;
        if (readyVisuals != null) readyVisuals.SetActive(ready);
        if (emptyVisuals != null) emptyVisuals.SetActive(!ready);
    }

    public override void Interact(PlayerInteractor playerInteractor)
    {
        if (!isReadyToHarvest || isDestroyed) return;

        if (itemDropper != null && harvestData.drops != null)
        {
            itemDropper.DropLoot(harvestData.drops);
        }

        worldHarvestableManager.MarkHarvested(this);
        SetReadyState(false);
        
        ShowFeedback($"Harvested {harvestData.resourceName}");
    }

    public override string GetPromptText(bool canInteract)
    {
        if (isDestroyed || harvestData == null) return "";
        if (!isReadyToHarvest) return $"{harvestData.resourceName} (Growing...)";
        
        return canInteract ? $"{harvestData.resourceName}\n[E] Harvest" : harvestData.resourceName;
    }

    public void OnPrimaryAction(DamageInfo damageInfo, InventorySlot selectedSlot)
    {
        if (isDestroyed) return;
        
        // Ensure player is using the correct tool (like ResourceNodeInteractable)
        if (selectedSlot == null || selectedSlot.IsEmpty || 
            selectedSlot.itemData.itemType != harvestData.requiredType || 
            selectedSlot.itemData.weaponData == null)
        {
            FeedbackManager.Instance?.ShowDamage(transform.position, $"Requires {harvestData.requiredType}");
            return;
        }

        TakeDamage(damageInfo);
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        if (isDestroyed) return;

        int damage = Mathf.Max(0, damageInfo.damage);
        if (damage <= 0) return;

        currentDurability -= damage;
        FeedbackManager.Instance?.ShowDamage(transform.position, damage.ToString());

        if (currentDurability <= 0) DestroyNode();
    }

    private void DestroyNode()
    {
        isDestroyed = true;
        GetComponent<Collider>().enabled = false;

        if (itemDropper != null && harvestData.drops != null)
        {
            itemDropper.DropLoot(harvestData.drops); 
        }

        worldHarvestableManager.MarkDestroyed(this);
        gameObject.SetActive(false);
    }
}