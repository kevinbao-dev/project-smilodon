using System.Collections.Generic;
using UnityEngine;

public class FoodUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FoodController foodController;
    [SerializeField] private List<FoodUISlot> foodSlots = new();

    [Header("Update Settings")]
    [SerializeField] private float refreshInterval = 1f;

    private float refreshTimer;

    private void OnEnable()
    {
        if (foodController != null)
        {
            foodController.OnFoodSlotsChanged += Refresh;
            foodController.OnFoodBonusesChanged += HandleFoodBonusesChanged;
        }

        Refresh();
    }

    private void OnDisable()
    {
        if (foodController != null)
        {
            foodController.OnFoodSlotsChanged -= Refresh;
            foodController.OnFoodBonusesChanged -= HandleFoodBonusesChanged;
        }
    }

    private void Update()
    {
        refreshTimer -= Time.deltaTime;

        if (refreshTimer <= 0f)
        {
            refreshTimer = refreshInterval;
            Refresh();
        }
    }

    private void HandleFoodBonusesChanged(int bonusHealth, int bonusStamina)
    {
        Refresh();
    }

    private void Refresh()
    {
        if (foodController == null)
        {
            ClearAllSlots();
            return;
        }

        List<FoodController.ActiveFoodDisplayData> activeFoods = foodController.GetActiveFoodDisplayData();

        for (int i = 0; i < foodSlots.Count; i++)
        {
            if (foodSlots[i] == null)
            {
                continue;
            }

            if (i < activeFoods.Count)
            {
                foodSlots[i].SetFood(activeFoods[i]);
            }
            else
            {
                foodSlots[i].SetEmpty();
            }
        }
    }

    private void ClearAllSlots()
    {
        foreach (FoodUISlot slot in foodSlots)
        {
            if (slot != null)
            {
                slot.SetEmpty();
            }
        }
    }
}