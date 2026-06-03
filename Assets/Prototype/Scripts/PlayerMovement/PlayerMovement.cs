using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private CinemachineInputAxisController cameraInputController;
    [SerializeField] private PlayerInventoryUI playerInventoryUI;
    [SerializeField] private Animator animator;
    [SerializeField] private GameStateController gameStateController;
    [SerializeField] private PlayerStamina playerStamina;

    [Header("Movement")]
    [SerializeField] private float defaultSpeed = 5.0f;
    [SerializeField] private float sprintSpeed = 10.0f;
    [SerializeField] private float walkSpeed = 2.5f;
    [SerializeField] private float rotationSpeed = 10.0f;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 10.0f;
    [SerializeField] private float gravity = -9.8f;

    [Header("Ground Reference")]
    [SerializeField] private float groundCheckRadius = 1.3f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask jumpableLayers;

    [Header("Zoom")]
    [SerializeField] private CinemachineCamera cinemachineCamera;
    [SerializeField] private float zoomSpeed = 2.0f;
    [SerializeField] private float minFov = 35.0f;

    [SerializeField] private float maxFov = 90.0f;

    [Header("Player Actions")]
    [SerializeField] private int jumpStaminaCost = 20;


    private PlayerInventory playerInventory;
    private CharacterController controller;
    private PlayerInputActions playerInputActions;
    private Vector2 movement;
    private Vector3 velocity;
    private bool isInventoryOpen;

    private bool isGrounded;
    private float airborneTime;


    
    //TODO: Refactor input logic to use gamestatecontroller.
    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        playerInventory = GetComponent<PlayerInventory>();
        playerStamina = GetComponent<PlayerStamina>();

        playerInputActions = new PlayerInputActions();

        playerInputActions.Player.Move.performed += ctx =>
            movement = ctx.ReadValue<Vector2>();
        playerInputActions.Player.Move.canceled += ctx =>
            movement = Vector2.zero;
        playerInputActions.Player.Zoom.performed += ctx =>
        {
            Vector2 scrollValue = ctx.ReadValue<Vector2>();
            HandleZoom(scrollValue.y);
        };

    }
    private void Start()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (cinemachineCamera == null)
        {
            cinemachineCamera = FindAnyObjectByType<CinemachineCamera>();
        }

        if (gameStateController == null)
        {
            gameStateController = FindAnyObjectByType<GameStateController>();
        }
    }

    private void OnEnable()
    {
        playerInputActions.Enable();
    }

    private void OnDisable()
    {
        playerInputActions.Disable();
    }

    private void Update()
    {
        CheckGrounded();

        // New code
        if (gameStateController != null && !gameStateController.CanMove)
        {
            animator.SetFloat("Speed", 0f, 0.2f, Time.deltaTime);
            ApplyOnlyGravity();
            return;
        }

        Vector3 horizontalVelocity = HandleMove();
        HandleJumpAndGravity();
        Vector3 finalVelocity = horizontalVelocity + velocity;
        controller.Move(finalVelocity * Time.deltaTime);

        if (IsSprinting())
        {
            playerStamina.DrainSprint(Time.deltaTime);
        } 
    }
    private Vector3 HandleMove()
    {
        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;
        float currentSpeed = defaultSpeed;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        Vector3 moveDirection = forward * movement.y + right * movement.x;

        if (gameStateController != null && gameStateController.CanSprintAndWalk)
        {
            if (playerInputActions.Player.Sprint.IsPressed() && playerStamina.CanSprint)
            {
                currentSpeed = sprintSpeed;
            }
            else if (playerInputActions.Player.Walk.IsPressed())
            {
                currentSpeed = walkSpeed;
            }
        }

        float animationSpeed = 0f;

        if (moveDirection.sqrMagnitude > 0.01f)
        {
            animationSpeed = currentSpeed / sprintSpeed;
            moveDirection.Normalize();
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
        animator.SetFloat("Speed", animationSpeed, 0.2f, Time.deltaTime);
        return (moveDirection * currentSpeed);

    }

    private void HandleJumpAndGravity()
    {
        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = -2.0f;
        }

        if (gameStateController != null && gameStateController.CanMove)
        {
            if (isGrounded && playerInputActions.Player.Jump.triggered)
            {
                if (playerStamina != null && playerStamina.TryUseStamina(jumpStaminaCost))
                {
                    velocity.y = Mathf.Sqrt(jumpHeight * -2.0f * gravity);
                }
            } 
        }

        velocity.y += gravity * Time.deltaTime;
        animator.SetBool("isGrounded", isGrounded);
        animator.SetFloat("Velocity", velocity.y);
    }
    
    private void ApplyOnlyGravity()
    {
        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = -2.0f;
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        animator.SetBool("isGrounded", isGrounded);
        animator.SetFloat("Velocity", velocity.y);
    }
    private void HandleZoom(float scrollY)
    {
        if (cinemachineCamera == null) return;
        if (Mathf.Abs(scrollY) < 0.01f) return;
        if (gameStateController != null  && !gameStateController.CanUseCameraZoom) return;

        float currentFov = cinemachineCamera.Lens.FieldOfView;

        float newFov = currentFov - scrollY * zoomSpeed;
        newFov = Mathf.Clamp(newFov, minFov, maxFov);

        cinemachineCamera.Lens.FieldOfView = newFov;
    }

    private void CheckGrounded()
    {
        isGrounded = IsGrounded();
        if (!isGrounded)
        {
            airborneTime += Time.deltaTime;
        }
        else
        {
            airborneTime = 0f;
        }

        animator.SetFloat("AirborneTime", airborneTime);
    }

    public bool IsGrounded()
    {
        return Physics.CheckSphere(
            groundCheck.position,
            groundCheckRadius,
            jumpableLayers
        );
    }

    public bool IsSprinting()
    {
        return playerInputActions.Player.Sprint.IsPressed()
            && movement.sqrMagnitude > 0.01f
            && gameStateController != null
            && gameStateController.CanSprintAndWalk
            && playerStamina != null
            && playerStamina.CanSprint;
    }
}
