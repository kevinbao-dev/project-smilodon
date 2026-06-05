using UnityEngine;
using System;

public abstract class Interactable : MonoBehaviour
{
    protected void ShowFeedback(string message)
    {
        FeedbackManager.Instance?.ShowStatusMessage(message);
    }
    public abstract void Interact(PlayerInteractor playerInteractor);

    public abstract string GetPromptText(bool canInteract);

}
