using UnityEngine;
using TMPro;

public class FadeText : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private float fadeSpeed = 1.0f;
    private bool isFading = false;

    private void Update()
    {
        if (!isFading) return;

        Color color = text.color;
        color.a -= fadeSpeed * Time.deltaTime;
        color.a = Mathf.Clamp01(color.a);
        text.color = color;

        if (color.a <= 0f)
        {
            isFading = false;
            text.gameObject.SetActive(false);
        }
    }

    public void StartFade(string message)
    {
        text.text = message;
        Color color = text.color;
        color.a = 1f;
        text.color = color;

        text.gameObject.SetActive(true);
        isFading = true;
    }
}