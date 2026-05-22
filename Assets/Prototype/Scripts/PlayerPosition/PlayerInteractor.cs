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
    private Interactable currentInteractable;
    private PlayerInputActions inputActions;
    private PlayerInventory inventory;

    void Awake()
    {
        inputActions = new PlayerInputActions();
        inventory = GetComponent<PlayerInventory>();
        if (playerCamera == null && Camera.main != null)
        {
            playerCamera = Camera.main;
        }
        inputActions.Player.Interact.performed += ctx =>
        {
            if (currentInteractable != null)
            {
                currentInteractable.Interact(this);
                HidePrompt();
            }
        };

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

    private void Update()
    {
        CheckForInteractableInFront();
    }
    public PlayerInventory GetPlayerInventory()
    {
        return inventory;
    }

    public void CheckForInteractableInFront()
    {
        Ray ray = playerCamera.ScreenPointToRay(screenCenter);
        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
        {
            Interactable interactable = hit.collider.GetComponent<Interactable>();
            if (interactable != null)
            {
                currentInteractable = interactable;
                ShowPrompt(interactable.GetPromptText());
                return;
            }
        }
        currentInteractable = null;
        HidePrompt();
    }
    private void ShowPrompt(string promptText)
    {
        interactionPromptText.text = promptText;
        interactionPromptText.gameObject.SetActive(true);
    }

    private void HidePrompt()
    {
        interactionPromptText.gameObject.SetActive(false);
    }
}
