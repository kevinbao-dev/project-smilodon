using UnityEngine;
using System;
using System.Collections.Generic;

public class FoodController : MonoBehaviour
{
    private class ActiveFoodBuff
    {
        public ItemData itemData;
        public FoodData foodData;
        public float remainingDuration;

        public ActiveFoodBuff(ItemData itemData, FoodData foodData)
        {
            this.itemData = itemData;
            this.foodData = foodData;
            remainingDuration = foodData.durationSeconds;
        }

        public float PercentRemaining
        {
            get
            {
                if (foodData == null || foodData.durationSeconds <= 0f)
                {
                    return 0f;
                }

                return Mathf.Clamp01(remainingDuration / foodData.durationSeconds);
            }
        }

        public int CurrentBonusHealth
        {
            get
            {
                return Mathf.CeilToInt(foodData.bonusHealth * PercentRemaining);
            }
        }

        public int CurrentBonusStamina
        {
            get
            {
                return Mathf.CeilToInt(foodData.bonusStamina * PercentRemaining);
            }
        }

        public bool CanRefresh
        {
            get
            {
                return PercentRemaining <= foodData.refreshPercentRemaining;
            }
        }

        public void Refresh()
        {
            remainingDuration = foodData.durationSeconds;
        }
    }

    public struct ActiveFoodDisplayData
    {
        public ItemData itemData;
        public float remainingDuration;
        public float maxDuration;
        public float percentRemaining;
        public int currentBonusHealth;
        public int currentBonusStamina;
        public bool canRefresh;

        public ActiveFoodDisplayData(
            ItemData itemData,
            float remainingDuration,
            float maxDuration,
            float percentRemaining,
            int currentBonusHealth,
            int currentBonusStamina,
            bool canRefresh
        )
        {
            this.itemData = itemData;
            this.remainingDuration = remainingDuration;
            this.maxDuration = maxDuration;
            this.percentRemaining = percentRemaining;
            this.currentBonusHealth = currentBonusHealth;
            this.currentBonusStamina = currentBonusStamina;
            this.canRefresh = canRefresh;
        }
    }

    [Header("Food Settings")]
    [SerializeField] private int foodSlotCount = 3;

    private readonly List<ActiveFoodBuff> activeFoodBuffs = new();

    private int previousBonusHealth;
    private int previousBonusStamina;

    public event Action OnFoodSlotsChanged;
    public event Action<int, int> OnFoodBonusesChanged;

    public int BonusHealth
    {
        get
        {
            int total = 0;
            foreach (ActiveFoodBuff buff in  activeFoodBuffs)
            {
                total += buff.CurrentBonusHealth;
            }

            return total;
        }
    }

    public int BonusStamina
    {
        get
        {
            int total = 0;
            foreach (ActiveFoodBuff buff in  activeFoodBuffs)
            {
                total += buff.CurrentBonusStamina;
            }

            return total;
        }
    }

    public bool HasOpenFoodSlot => activeFoodBuffs.Count < foodSlotCount;

    private void Awake()
    {
        previousBonusHealth = BonusHealth;
        previousBonusStamina = BonusStamina;
    }

    private void Update()
    {
        TickFoodDurations();
        CheckForBonusChanges();
    }

    public bool TryConsumeFood(ItemData itemData)
    {
        if (itemData == null) return false;
        if (itemData.foodData == null) return false;

        ActiveFoodBuff existingBuff = GetActiveFoodBuff(itemData);

        if (existingBuff != null)
        {
            return TryRefreshExistingFood(existingBuff);
        }

        if (!HasOpenFoodSlot)
        {
            //TODO: Feedback prompt for all food slots full
            Debug.Log("Cant eat, all food slots full");
            return false;
        }

        AddNewFoodBuff(itemData, itemData.foodData);
        return true;
    } 

    private bool TryRefreshExistingFood(ActiveFoodBuff existingBuff)
    {
        if (!existingBuff.CanRefresh)
        {
            //TODO: Feedback prompt for cannot refresh
            Debug.Log($"Cannot refresh food {existingBuff.itemData.itemName} yet");
            return false;
        }

        existingBuff.Refresh();
        OnFoodSlotsChanged?.Invoke();
        ForceBonusChangedEvent();
        return true;
    }

    private void AddNewFoodBuff(ItemData itemData, FoodData foodData)
    {
        ActiveFoodBuff activeFoodBuff = new(itemData, foodData);

        activeFoodBuffs.Add(activeFoodBuff);
        
        OnFoodSlotsChanged?.Invoke();
        ForceBonusChangedEvent();
    }

    private void TickFoodDurations()
    {
        bool foodSlotsChanged = false;
        
        for (int i = activeFoodBuffs.Count -1; i >= 0; i--)
        {
            activeFoodBuffs[i].remainingDuration -= Time.deltaTime;
            activeFoodBuffs[i].remainingDuration = Mathf.Max(activeFoodBuffs[i].remainingDuration, 0f);

            if (activeFoodBuffs[i].remainingDuration <= 0f)
            {
                activeFoodBuffs.RemoveAt(i);
                foodSlotsChanged = true;
            }
        }

        if (foodSlotsChanged)
        {
            OnFoodSlotsChanged?.Invoke();
        }
    }

    private void CheckForBonusChanges()
    {
        int currentBonusHealth = BonusHealth;
        int currentBonusStamina = BonusStamina;

        if (currentBonusHealth == previousBonusHealth && currentBonusStamina == previousBonusStamina)
        {
            return;
        }

        previousBonusHealth = currentBonusHealth;
        previousBonusStamina = currentBonusStamina;

        OnFoodBonusesChanged?.Invoke(currentBonusHealth, currentBonusStamina);
    }

    private void ForceBonusChangedEvent()
    {
        previousBonusHealth = BonusHealth;
        previousBonusStamina = BonusStamina;

        OnFoodBonusesChanged?.Invoke(previousBonusHealth, previousBonusStamina);
    }

    private ActiveFoodBuff GetActiveFoodBuff(ItemData itemData)
    {
        foreach (ActiveFoodBuff buff in activeFoodBuffs)
        {
            if (buff.itemData == itemData)
            {
                return buff;
            }
        }

        return null;
    }

    public List<ActiveFoodDisplayData> GetActiveFoodDisplayData()
    {
        List<ActiveFoodDisplayData> displayData = new();

        foreach (ActiveFoodBuff buff in activeFoodBuffs)
        {
            displayData.Add(new ActiveFoodDisplayData(
                buff.itemData,
                buff.remainingDuration,
                buff.foodData.durationSeconds,
                buff.PercentRemaining,
                buff.CurrentBonusHealth,
                buff.CurrentBonusStamina,
                buff.CanRefresh
            ));
        }

        return displayData;
    }

    public List<ActiveFoodBuffSaveData> GetSaveData()
    {
        List<ActiveFoodBuffSaveData> saveData = new();

        foreach (ActiveFoodBuff buff in activeFoodBuffs)
        {
            if (buff == null) continue;
            if (buff.itemData == null) continue;
            if (buff.foodData == null) continue;
            if (buff.remainingDuration <= 0f) continue;

            saveData.Add(new ActiveFoodBuffSaveData{
                itemId = buff.itemData.itemId,
                remainingDuration = buff.remainingDuration
            });
        }

        return saveData;
    }

    public void LoadSaveData(
        List<ActiveFoodBuffSaveData> savedFoodBuffs,
        GameDataDatabase gameDataDatabase
    )
    {
        activeFoodBuffs.Clear();

        if (savedFoodBuffs == null)
        {
            OnFoodSlotsChanged?.Invoke();
            ForceBonusChangedEvent();
            return;
        }

        foreach (ActiveFoodBuffSaveData saved in savedFoodBuffs)
        {
            if (saved == null) continue;
            if (string.IsNullOrEmpty(saved.itemId)) continue;
            if (saved.remainingDuration <= 0f) continue;
            if (activeFoodBuffs.Count >= foodSlotCount) break;

            ItemData itemData = gameDataDatabase.GetItemById(saved.itemId);
            
            if (itemData == null) continue;
            if (itemData.foodData == null) continue;

            ActiveFoodBuff loadedBuff = new(itemData, itemData.foodData);

            loadedBuff.remainingDuration = Mathf.Clamp(
                saved.remainingDuration,
                0f,
                itemData.foodData.durationSeconds
            );

            activeFoodBuffs.Add(loadedBuff);
        }

        OnFoodSlotsChanged?.Invoke();
        ForceBonusChangedEvent();
    }




    
}