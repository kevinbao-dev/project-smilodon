using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FoodUISlot : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private GameObject refreshNotReadyIndicator;
    [SerializeField] private GameObject refreshReadyIndicator;

    public void SetEmpty()
    {
        if (iconImage != null)
        {
            iconImage.enabled = false;
            iconImage.sprite = null;
        }

        if (timerText != null)
        {
            timerText.text = "";
        }

        if (refreshNotReadyIndicator != null)
        {
            refreshNotReadyIndicator.SetActive(false);
        }

        if (refreshReadyIndicator != null)
        {
            refreshReadyIndicator.SetActive(false);
        }
    }

    public void SetFood(FoodController.ActiveFoodDisplayData foodData)
    {
        if (iconImage != null)
        {
            iconImage.enabled = true;
            iconImage.sprite = foodData.itemData.icon;
        }
        if (timerText != null)
        {
            timerText.text = FormatMinutes(foodData.remainingDuration);
        }
        
        if (refreshNotReadyIndicator != null)
        {
            refreshNotReadyIndicator.SetActive(!foodData.canRefresh);
        }

        if (refreshReadyIndicator != null)
        {
            refreshReadyIndicator.SetActive(foodData.canRefresh);
        }
    }

    private string FormatMinutes(float seconds)
    {
        seconds = Mathf.Max(seconds, 0f);

        if (seconds < 60f)
        {
            return "<1M";
        }

        int minutes = Mathf.CeilToInt(seconds / 60f);
        return $"{minutes}M";
    }
}