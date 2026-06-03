using UnityEngine;

[CreateAssetMenu(menuName = "Items/Food Data")]
public class FoodData : ScriptableObject
{
    [Header("Food Bonuses")]
    public int bonusHealth;
    public int bonusStamina;

    [Header("Duration")]
    public float durationSeconds = 300f;
    
    [Header("Refresh")]
    [Range(0f, 1f)]
    public float refreshPercentRemaining = 0.5f;
}