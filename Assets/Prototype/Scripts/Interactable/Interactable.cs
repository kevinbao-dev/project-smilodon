using UnityEngine;
using System;

public abstract class Interactable : MonoBehaviour
{
    public static event Action<string> OnFeedbackMessageRequested;
    protected void ShowFeedback(string message)
    {
        OnFeedbackMessageRequested?.Invoke(message);
    }
    public abstract void Interact(PlayerInteractor playerInteractor);

    public abstract string GetPromptText(bool canInteract);

}
