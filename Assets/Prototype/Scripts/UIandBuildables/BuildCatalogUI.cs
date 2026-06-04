using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class BuildCatalogUI : MonoBehaviour
{
    [Header("Category Buttons")]
    [SerializeField] private Button basicsButton;
    [SerializeField] private Button craftingButton;
    [SerializeField] private Button furnitureButton;
    [SerializeField] private Button utilitiesButton;

    [Header("Grid")]
    [SerializeField] private List<BuildCatalogSlotUI> slotUis = new();

    [Header("Details")]
    [SerializeField] private BuildableDisplayUI selectedBuildableDisplay;

    [Header("Data")]
    [SerializeField] private List<BuildableData> allBuildables = new();
    [SerializeField] private BuildModeController buildModeController;
    [SerializeField] private GameStateController gameStateController;

    [Header("References")]
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private PlayerDiscoveryController discoveryController;

    private readonly List<BuildableData> visibleBuildables = new();

    private BuildCategory currentCategory = BuildCategory.Basics;
    private int selectedIndex = -1;
    private BuildableData selectedBuildable;

    private void Awake()
    {
        InitializeSlots();
        WireCategoryButtons();
        ClearSelectedBuildable();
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

        Refresh();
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

    private void InitializeSlots()
    {
        for (int i = 0; i < slotUis.Count; i++)
        {
            if (slotUis[i] == null) continue;

            slotUis[i].Initialize(i);

            slotUis[i].OnSlotClicked -= HandleSlotClicked;
            slotUis[i].OnSlotHoveredChanged -= HandleSlotHoveredChanged;

            slotUis[i].OnSlotClicked += HandleSlotClicked;
            slotUis[i].OnSlotHoveredChanged += HandleSlotHoveredChanged;
        }
    }

    private void WireCategoryButtons()
    {
        if (basicsButton != null)
        {
            basicsButton.onClick.RemoveListener(SetCategoryBasics);
            basicsButton.onClick.AddListener(SetCategoryBasics);
        }

        if (craftingButton != null)
        {
            craftingButton.onClick.RemoveListener(SetCategoryCrafting);
            craftingButton.onClick.AddListener(SetCategoryCrafting);
        }

        if (furnitureButton != null)
        {
            furnitureButton.onClick.RemoveListener(SetCategoryFurniture);
            furnitureButton.onClick.AddListener(SetCategoryFurniture);
        }

        if (utilitiesButton != null)
        {
            utilitiesButton.onClick.RemoveListener(SetCategoryUtilities);
            utilitiesButton.onClick.AddListener(SetCategoryUtilities);
        }
    }

    public void SetCategoryBasics()
    {
        SetCategory(BuildCategory.Basics);
    }

    public void SetCategoryCrafting()
    {
        SetCategory(BuildCategory.Crafting);
    }

    public void SetCategoryFurniture()
    {
        SetCategory(BuildCategory.Furniture);
    }

    public void SetCategoryUtilities()
    {
        SetCategory(BuildCategory.Utilities);
    }

    private void SetCategory(BuildCategory category)
    {
        currentCategory = category;
        ClearSelectedBuildable();
        Refresh();
    }

    public void Refresh()
    {
        visibleBuildables.Clear();

        foreach (BuildableData buildable in allBuildables)
        {
            if (buildable == null) continue;
            if (buildable.category != currentCategory) continue;

            if (discoveryController != null && !discoveryController.IsBuildableUnlocked(buildable))
            {
                continue;
            }

            visibleBuildables.Add(buildable);
        }

        for (int i = 0; i < slotUis.Count; i++)
        {
            if (slotUis[i] == null) continue;

            if (i < visibleBuildables.Count)
            {
                slotUis[i].SetBuildable(visibleBuildables[i]);
            }
            else
            {
                slotUis[i].Clear();
            }
        }

        UpdateSlotSelection();
    }

    private void HandleInventoryUpdated()
    {
        if (selectedBuildable == null) return;
        selectedBuildableDisplay.SetBuildable(selectedBuildable);
    }

    private void HandleDiscoveryChanged()
    {
        ClearSelectedBuildable();
        Refresh();
    }

    private void HandleSlotClicked(int index, PointerEventData.InputButton button)
    {
        if (button != PointerEventData.InputButton.Left) return;
        if (index < 0 || index >= visibleBuildables.Count) return;

        if (selectedIndex == index)
        {
            ClearSelectedBuildable();
            return;
        }

        selectedIndex = index;
        selectedBuildable = visibleBuildables[index];

        UpdateSelectedDetails(selectedBuildable);
        UpdateSlotSelection();

        if (buildModeController != null)
        {
            buildModeController.SelectBuildable(selectedBuildable);
        }

        if (gameStateController != null)
        {
            gameStateController.RequestCloseBuildCatalog();
        }
    }

    private void HandleSlotHoveredChanged(int index, bool isHovered)
    {
        int hoveredIndex = isHovered ? index : -1;

        for (int i = 0; i < slotUis.Count; i++)
        {
            if (slotUis[i] == null) continue;

            slotUis[i].SetHovered(i == hoveredIndex);
        }

        if (isHovered && index >= 0 && index < visibleBuildables.Count)
        {
            UpdateSelectedDetails(visibleBuildables[index]);
        }
        else
        {
            UpdateSelectedDetails(selectedBuildable);
        }
    }

    private void UpdateSelectedDetails(BuildableData targetBuildable)
    {
        if (selectedBuildableDisplay == null) return;

        selectedBuildableDisplay.SetBuildable(targetBuildable);
    }

    private void ClearSelectedBuildable()
    {
        selectedIndex = -1;
        selectedBuildable = null;

        if (selectedBuildableDisplay != null)
        {
            selectedBuildableDisplay.Clear();
        }

        if (buildModeController != null)
        {
            buildModeController.SelectBuildable(selectedBuildable);
        }

        UpdateSlotSelection();
    }

    private void UpdateSlotSelection()
    {
        for (int i = 0; i < slotUis.Count; i++)
        {
            if (slotUis[i] == null) continue;

            slotUis[i].SetSelected(i == selectedIndex);
        }
    }
}