using UnityEngine;
using TMPro;
using System.Collections;

public class DamagePopup : MonoBehaviour
{
    [SerializeField] private float lifetime = 1.5f;
    [SerializeField] private float floatSpeed = 300f;
    [SerializeField] private float xOffset = 50f;
    [SerializeField] private float yOffset = 50f;
    private TMP_Text damageText;
    private RectTransform rectTransform;

    private void Awake()
    {
        damageText = GetComponent<TMP_Text>();
        rectTransform = GetComponent<RectTransform>();
    }

    public void Initialize(string damage)
    {
        Vector2 damageTextOffset = new Vector2(
            Random.Range(-xOffset, xOffset),
            Random.Range(-yOffset, yOffset)
        );

        rectTransform.anchoredPosition += damageTextOffset;
        damageText.text = damage;
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        rectTransform.anchoredPosition += Vector2.up * 300f * Time.deltaTime;
    }

}