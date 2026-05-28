using UnityEngine;

public class DoorInteractable : Interactable
{
    [SerializeField] private string doorPromptText = "Press [E] to Open the Door!!";
    private bool isOpen;

    public override void Interact(PlayerInteractor playerInteractor)
    {
        isOpen = !isOpen;
        if (isOpen)
        {
            transform.rotation = Quaternion.Euler(0, 90, 0);
        }
        else
        {
            transform.rotation = Quaternion.Euler(0, 0, 0);
        }
    }

    public override string GetPromptText(bool canInteract)
    {
        return doorPromptText;
    }
}
