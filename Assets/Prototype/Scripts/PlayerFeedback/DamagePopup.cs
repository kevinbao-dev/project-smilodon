using UnityEngine;
using TMPro;
using System.Collections;

public class DamagePopup : MonoBehaviour
{
    [SerializeField] private float lifetime = 1.5f;
    [SerializeField] private float floatSpeed = 750;
    [SerializeField] private float xOffset = 300;
    [SerializeField] private float yOffset = 200;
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
        rectTransform.anchoredPosition += Vector2.up * floatSpeed * Time.deltaTime;
    }

}