using UnityEngine;
using TMPro;
using System.Collections;

public class DamagePopup : MonoBehaviour
{
    [SerializeField] private float lifetime = 1.5f;
    [SerializeField] private float floatSpeed = 150f;
    [SerializeField] private float xOffset = 50f;
    [SerializeField] private float yOffset = 150;
    private TMP_Text damageText;
    private RectTransform rectTransform;

    private void Awake()
    {
        damageText = GetComponent<TMP_Text>();
        rectTransform = GetComponent<RectTransform>();
    }

    public void Initialize(string damage)
    {
        damageText.text = damage;       
        rectTransform.anchoredPosition += new Vector2(
            Random.Range(-xOffset, xOffset),
            Random.Range(-yOffset, yOffset)
        );

        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        rectTransform.Translate(Vector2.up * floatSpeed * Time.deltaTime, Space.Self);
    }

}