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

    private PlayerInventory playerInventory;
    private CharacterController controller;
    private PlayerInputActions playerInputActions;
    private Vector2 movement;
    private Vector3 velocity;
    private bool isInventoryOpen;

    private bool isGrounded;

    private float airborneTime;
    


    private void Awake()
    {   
        controller = GetComponent<CharacterController>();
        playerInventory = GetComponent<PlayerInventory>();
        playerInputActions = new PlayerInputActions();

        playerInputActions.Player.Move.performed += ctx =>
            movement = ctx.ReadValue<Vector2>();
        playerInputActions.Player.Move.canceled += ctx =>
            movement = Vector2.zero;
    }
    private void Start()
    {
        PlayerInventoryUI inventoryUI = GetComponent<PlayerInventoryUI>();
        inventoryUI.OnInventoryOpenChanged += open => isInventoryOpen = open;
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void OnEnable()
    {
        playerInputActions.Enable();
        playerInventoryUI.OnInventoryOpenChanged += HandleInventoryOpenChanged;
    }

    private void OnDisable()
    {
        playerInputActions.Disable();
        playerInventoryUI.OnInventoryOpenChanged -= HandleInventoryOpenChanged;
    }

    private void Update()
    {
        CheckGrounded();
        Move();
        Jump();
    }

    private void HandleInventoryOpenChanged(bool isInventoryOpen)
    {
        cameraInputController.enabled = !isInventoryOpen;
    }
    private void Move()
    {
        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;
        float currentSpeed = defaultSpeed;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        Vector3 moveDirection = forward * movement.y + right * movement.x;

        if (playerInputActions.Player.Sprint.IsPressed() && !isInventoryOpen)
        {
            currentSpeed = sprintSpeed;
        }
        else if (playerInputActions.Player.Walk.IsPressed() && !isInventoryOpen)
        {
            currentSpeed = walkSpeed;
        }

        controller.Move(moveDirection * currentSpeed * Time.deltaTime);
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

    }

    private void Jump()
    {   
        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = -2.0f;
        }

        if (isGrounded && playerInputActions.Player.Jump.triggered)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2.0f * gravity);
        }

        velocity.y += gravity * Time.deltaTime;

        controller.Move(velocity * Time.deltaTime);
        animator.SetBool("isGrounded", isGrounded);
        animator.SetFloat("Velocity", velocity.y);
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
}
