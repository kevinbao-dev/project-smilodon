using UnityEngine;
using TMPro;

public class FadeText : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private float fadeSpeed = 2.0f;
    [SerializeField] private float preFadeDuration = 2.0f;
    private bool isFading = false;
    private float timer;

    
    // // TODO: see if we can refactor so onnly gamestatecontroller broadcasts;
    // private void OnEnable()
    // {
    //     Interactable.OnFeedbackMessageRequested += Show;
    //     ItemTransactionSystem.OnFeedbackMessageRequested += Show;
    //     GameStateController.OnFeedbackMessageRequested += Show;
    //     PlayerDiscoveryController.OnFeedbackMessageRequested += Show;
    // }

    // private void OnDisable()
    // {
    //     Interactable.OnFeedbackMessageRequested -= Show;
    //     ItemTransactionSystem.OnFeedbackMessageRequested -= Show;
    //     GameStateController.OnFeedbackMessageRequested -= Show;
    //     PlayerDiscoveryController.OnFeedbackMessageRequested -= Show;
    // }
    // private void Update()
    // {
    //     if (!isFading) return;

    //     timer -= Time.deltaTime;

    //     if (timer > 0f) return;

    //     Color color = text.color;
    //     color.a -= fadeSpeed * Time.deltaTime;
    //     color.a = Mathf.Clamp01(color.a);
    //     text.color = color;

    //     if (color.a <= 0f)
    //     {
    //         isFading = false;
    //         text.gameObject.SetActive(false);
    //     }
    // }

    // public void Show(string message)
    // {
    //     text.text = message;
    //     Color color = text.color;
    //     color.a = 1f;
    //     text.color = color;

    //     timer = preFadeDuration;
    //     text.gameObject.SetActive(true);
    //     isFading = true;
    // }
}