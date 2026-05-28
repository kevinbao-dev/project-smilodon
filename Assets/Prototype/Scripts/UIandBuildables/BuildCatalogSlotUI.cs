using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BuildCatalogSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("Visuals")]
    [SerializeField] private Image iconImage;
    [SerializeField] private GameObject selectedHighlight;
    [SerializeField] private GameObject hoveredHighlight;
    [SerializeField] private GameObject lockedOverlay;

    public event Action<int, PointerEventData.InputButton> OnSlotClicked;
    public event Action<int, bool> OnSlotHoveredChanged;

    private int index;
    private BuildableData slotbuildableData;

    public void Initialize(int index)
    {
        this.index = index;
        SetSelected(false);
        SetHovered(false);
    }

    public void SetBuildable(BuildableData buildableData, bool isLocked = false)
    {
        slotbuildableData = buildableData;

        if (slotbuildableData == null)
        {
            Clear();
            return;
        }

        if (iconImage != null)
        {
            iconImage.enabled = slotbuildableData.icon != null;
            iconImage.sprite = slotbuildableData.icon;
        }

        if (lockedOverlay != null)
        {
            lockedOverlay.SetActive(isLocked);
        }

        gameObject.SetActive(true);
    }

    public void Clear()
    {
        slotbuildableData = null;

        if (iconImage != null)
        {
            iconImage.enabled = false;
            iconImage.sprite = null;
        }

        if (lockedOverlay != null)
        {
            lockedOverlay.SetActive(false);
        }

        SetSelected(false);
        SetHovered(false);
    }

    public void SetSelected(bool isSelected)
    {
        if (selectedHighlight != null)
        {
            selectedHighlight.SetActive(isSelected);
        }
    }

    public void SetHovered(bool isHovered)
    {
        if (hoveredHighlight != null)
        {
            hoveredHighlight.SetActive(isHovered);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        OnSlotHoveredChanged?.Invoke(index, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        OnSlotHoveredChanged?.Invoke(index, false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnSlotClicked?.Invoke(index, eventData.button);
    }
}