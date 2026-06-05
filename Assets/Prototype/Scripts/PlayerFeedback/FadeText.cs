using UnityEngine;
using TMPro;
using System.Collections;

public class FadeText : MonoBehaviour
{
    [SerializeField] private TMP_Text text;

    [Header("Fade Settings")]
    [SerializeField] private float preFadeDuration = 2.0f;
    [SerializeField] private float fadeSpeed = 2.0f;

    private Coroutine fadeCoroutine;

    public float TotalDuration
    {
        get
        {
            float fadeDuration = fadeSpeed > 0f ? 1f / fadeSpeed : 0f;
            return preFadeDuration + fadeDuration;
        }
    }

    private void Awake()
    {
        if (text == null)
        {
            text = GetComponent<TMP_Text>();
        }
    }

    public void Show(
        string message,
        bool autoFade = true,
        bool destroyAfterFade = true
    )
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        text.text = message;

        Color color = text.color;
        color.a = 1f;
        text.color = color;

        gameObject.SetActive(true);

        if (autoFade)
        {
            fadeCoroutine = StartCoroutine(FadeRoutine(destroyAfterFade));
        }
    }

    public void HideImmediate()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        Destroy(gameObject);
    }

    private IEnumerator FadeRoutine(bool destroyAfterFade)
    {
        yield return new WaitForSeconds(preFadeDuration);

        Color color = text.color;

        while (color.a > 0f)
        {
            color.a -= fadeSpeed * Time.deltaTime;
            color.a = Mathf.Clamp01(color.a);
            text.color = color;

            yield return null;
        }

        fadeCoroutine = null;

        if (destroyAfterFade)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}