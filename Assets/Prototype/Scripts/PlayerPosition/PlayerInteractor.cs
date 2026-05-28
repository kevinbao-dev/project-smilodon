using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private TMP_Text interactionPromptText;
    [SerializeField] private GameObject crosshair;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactDistance = 5.0f; 
    [SerializeField] private Vector3 screenCenter;
    [SerializeField] private LayerMask interactableLayers;
    [SerializeField] private GameStateController gameStateController;
    private Interactable currentInteractable;
    private PlayerInputActions inputActions;
    private PlayerInventory inventory;
    private PlayerInventoryUI inventoryUI;
    private bool isInventoryOpen;
    
    //TODO: Refactor input logic to use gamestatecontroller.
    void Awake()
    {
        inputActions = new PlayerInputActions();
        inventory = GetComponent<PlayerInventory>();
        inventoryUI = GetComponent<PlayerInventoryUI>();
        if (playerCamera == null && Camera.main != null)
        {
            playerCamera = Camera.main;
        }
        inputActions.Player.Interact.performed += ctx =>
        {
            if (gameStateController != null && gameStateController.CanInteract)
            {
                if (currentInteractable != null)
                {
                    if (isInventoryOpen && inventoryUI != null && inventoryUI.gameObject.activeSelf)
                    {
                        inventoryUI.CloseInventory();
                    }
                    else
                    {
                        currentInteractable.Interact(this);
                    }
                } 
                else
                {
                    if (isInventoryOpen && inventoryUI != null && inventoryUI.gameObject.activeSelf)
                    {
                        inventoryUI.CloseInventory();
                    }
                }
            }
        };

        inventoryUI.OnInventoryOpenChanged += HandleInventoryOpenChanged;
        screenCenter = new Vector3(Screen.width / 2f, Screen.height / 2f);
    }
    private void Start()
    {   
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        crosshair.SetActive(true);
        HidePrompt();
    }
    private void OnEnable()
    {
        inputActions.Enable();
    }

    private void OnDisable()
    {
        inputActions.Disable();
    }

    private void LateUpdate()
    {
        if (isInventoryOpen)
        {
            if (currentInteractable != null)
            {
                currentInteractable = null;
                HidePrompt();
            }
            return;
        }

        CheckForInteractableInFront();
    }
    public PlayerInventory GetPlayerInventory()
    {
        return inventory;
    }

    public void CheckForInteractableInFront()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactableLayers))
        {
            Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
            if (interactable != null)
            {
                currentInteractable = interactable;
                bool canInteract = gameStateController != null && gameStateController.CanInteract;
                ShowPrompt(interactable.GetPromptText(canInteract));
                return;
            }
        }
        currentInteractable = null;
        HidePrompt();
    }
    private void ShowPrompt(string promptText)
    {
        if (string.IsNullOrEmpty(promptText))
        {
            SetPromptAlpha(0f);
            return;
        }
        if (interactionPromptText.text != promptText)
        {
            interactionPromptText.text = promptText; 
        }
            SetPromptAlpha(1f);
    }

    private void HidePrompt()
    {
        if (interactionPromptText.color.a > 0f)
        {
            SetPromptAlpha(0f);
        }
    }

    private void SetPromptAlpha(float alpha)
    {
        Color color = interactionPromptText.color;
        color.a = alpha;
        interactionPromptText.color = color;
    }

    private void HandleInventoryOpenChanged(bool isOpened)
    {
        isInventoryOpen = isOpened;
        crosshair.SetActive(!isOpened);
        if (isOpened)
        {
            HidePrompt();
        }
    }

    public Interactable GetCurrentInteractable()
    {
        return currentInteractable;
    }
}
