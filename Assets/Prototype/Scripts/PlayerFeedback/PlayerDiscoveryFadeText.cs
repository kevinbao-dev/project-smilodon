using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class DiscoveryFadeText : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private float fadeSpeed = 2.0f;
    [SerializeField] private float preFadeDuration = 2.0f;
    [SerializeField] private float delayBetweenMessages = 0.25f;

    // private readonly Queue<string> messageQueue = new();

    // private Coroutine queueCoroutine;

    // private void OnEnable()
    // {
    //     PlayerDiscoveryController.OnFeedbackMessageRequested += QueueMessage;
    // }

    // private void OnDisable()
    // {
    //     PlayerDiscoveryController.OnFeedbackMessageRequested -= QueueMessage;

    //     if (queueCoroutine != null)
    //     {
    //         StopCoroutine(queueCoroutine);
    //         queueCoroutine = null;
    //     }
    // }

    // private void QueueMessage(string message)
    // {
    //     if (string.IsNullOrWhiteSpace(message))
    //     {
    //         return;
    //     }

    //     messageQueue.Enqueue(message);

    //     if (queueCoroutine == null)
    //     {
    //         queueCoroutine = StartCoroutine(ProcessQueue());
    //     }
    // }

    // private IEnumerator ProcessQueue()
    // {
    //     while (messageQueue.Count > 0)
    //     {
    //         string message = messageQueue.Dequeue();

    //         yield return ShowMessage(message);

    //         if (messageQueue.Count > 0)
    //         {
    //             yield return new WaitForSeconds(delayBetweenMessages);
    //         }
    //     }

    //     queueCoroutine = null;
    // }

    // private IEnumerator ShowMessage(string message)
    // {
    //     text.text = message;

    //     Color color = text.color;
    //     color.a = 1f;
    //     text.color = color;

    //     text.gameObject.SetActive(true);

    //     yield return new WaitForSeconds(preFadeDuration);

    //     while (text.color.a > 0f)
    //     {
    //         color = text.color;
    //         color.a -= fadeSpeed * Time.deltaTime;
    //         color.a = Mathf.Clamp01(color.a);
    //         text.color = color;

    //         yield return null;
    //     }

    //     text.gameObject.SetActive(false);
    // }
}