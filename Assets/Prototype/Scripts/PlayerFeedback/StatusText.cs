using UnityEngine;
using TMPro;

public class StatusText : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private GameStateController gameStateController;
    private float timer;

    // private void OnEnable()
    // {
    //     gameStateController.OnStatusShowMessageRequested += HandleShowMessage;
    //     gameStateController.OnStatusHideRequested += HandleHideMessage;
    // }

    // private void OnDisable()
    // {
    //     gameStateController.OnStatusShowMessageRequested -= HandleShowMessage;
    //     gameStateController.OnStatusHideRequested -= HandleHideMessage;
    // }
    // public void HandleShowMessage(string message)
    // {
    //     if (text == null) return;
    //     text.text = message;
    //     text.enabled = true;

    //     //TODO: Add fun context-specific message effects??
    // }

    // public void HandleHideMessage()
    // {
    //     if (text == null) return;
    //     text.text = "";
    //     text.enabled = false;
    // }
}