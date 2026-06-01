using UnityEngine;
using TMPro;
using System;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int baseHealth = 50;

    [Header("Damage Display")]
    [SerializeField] private DamagePopup damagePopupPrefab;
    [SerializeField] private RectTransform damagePopupParent;
    [SerializeField] private Canvas damagePopupCanvas;

    [Header("VFX Configuration")]
    //[SerializeField] private PlayerVFX enemyVFX;

    private int currentHealth;

    public event Action<int, int> OnPlayerHealthChanged;
    public event Action OnDied;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => baseHealth;

    public void Awake()
    {
        currentHealth = baseHealth;
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0);
        OnPlayerHealthChanged?.Invoke(currentHealth, MaxHealth);

        DisplayDamage(damage.ToString());

        if (currentHealth <= 0)
        {
            Die();
            //TODO: Handle death
        }
            
    }

    private void Die()
    {
        Debug.Log("Player died. Decide what to do later.");
    }

    private void DisplayDamage(string damageText)
    {

        DamagePopup popup = Instantiate(
            damagePopupPrefab,
            damagePopupParent,
            false
        );

        RectTransform popupRect = popup.GetComponent<RectTransform>();
        Vector3 targetWorldPosition = transform.position;
        Vector2 screenPosition = Camera.main.WorldToScreenPoint(targetWorldPosition);
        Vector2 screenCenter = new Vector2(
            Screen.width / 2f,
            Screen.height / 2f
        );
        Vector2 blendedScreenPosition = Vector2.Lerp(screenCenter, screenPosition, 0.6f);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            damagePopupParent,
            blendedScreenPosition,
            null,
            out Vector2 localPoint
        );

        popupRect.anchoredPosition = localPoint;
        popup.Initialize(damageText);
    }
}
