using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using System.Collections;

public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private CinemachineInputAxisController cameraInputController;
    [SerializeField] private PlayerInventoryUI playerInventoryUI;
    [SerializeField] private Animator animator;
    [SerializeField] private GameStateController gameStateController;
    [SerializeField] private PlayerStamina playerStamina;
    [SerializeField] private PlayerAction playerAction;

    [Header("Movement")]
    [SerializeField] private float defaultSpeed = 5.0f;
    [SerializeField] private float sprintSpeed = 10.0f;
    [SerializeField] private float walkSpeed = 2.5f;
    [SerializeField] private float rotationSpeed = 10.0f;
    [SerializeField] private float attackMoveSpeed = 1.0f;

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
    
    [Header("Combat Feel")]
    [SerializeField] private float attackLungeForce = 0.0f; // Initial burst of speed
    [SerializeField] private float lungeDrag = 8.0f; // How fast the lunge slows down

    [Header("Aiming Visual Offset")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private float aimingVisualYawOffset = 80f;
    [SerializeField] private float aimingVisualTurnSpeed = 8f;
    [SerializeField] private float aimingVisualReturnTurnSpeed = 4f;
    
    [Header("Dodge")]
    [SerializeField] private float dodgeSpeed = 8.0f;
    [SerializeField] private float dodgeDuration = 0.75f; // Match this to your animation length
    [SerializeField] private int dodgeStaminaCost = 15;


    private Vector3 activeDodgeVelocity;

    private Quaternion defaultVisualLocalRotation;

    private Vector3 lungeVelocity;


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
        playerAction = GetComponent<PlayerAction>();

        playerInputActions.Player.Move.performed += ctx =>
            movement = ctx.ReadValue<Vector2>();
        playerInputActions.Player.Move.canceled += ctx =>
            movement = Vector2.zero;
        playerInputActions.Player.Zoom.performed += ctx =>
        {
            Vector2 scrollValue = ctx.ReadValue<Vector2>();
            HandleZoom(scrollValue.y);
        };

        playerInputActions.Player.Dodge.performed += ctx => TryDodge();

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

        if (visualRoot != null)
        {
            defaultVisualLocalRotation = visualRoot.localRotation;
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

        if (gameStateController != null && !gameStateController.CanMove)
        {
            return;
        }

        HandleJumpAndGravity();
        lungeVelocity = Vector3.Lerp(lungeVelocity, Vector3.zero, lungeDrag * Time.deltaTime);

        Vector3 finalVelocity;

        // If dodging, override all normal movement with the dodge velocity
        if (gameStateController.IsDodging)
        {
            finalVelocity = activeDodgeVelocity + velocity; 
        }
        else
        {
            Vector3 horizontalVelocity = HandleMove();
            finalVelocity = horizontalVelocity + velocity + lungeVelocity;
            HandleAimingVisualOffset();
        }

        controller.Move(finalVelocity * Time.deltaTime);

        if (IsSprinting() && !gameStateController.IsDodging)
        {
            playerStamina.DrainSprint(Time.deltaTime);
        } 
    }

    private void TryDodge()
    {
        // Prevent dodging if already dodging, attacking, aiming, or out of stamina/airborne
        if (gameStateController.IsDodging || gameStateController.IsAttacking || 
            playerAction.IsAimingBow || !isGrounded) return;

        if (playerStamina.TryUseStamina(dodgeStaminaCost))
        {
            StartCoroutine(DodgeRoutine());
        }
    }

    private IEnumerator DodgeRoutine()
    {
        gameStateController.SetDodgingState(true);
        animator.SetTrigger("Dodge"); // Make sure you add this trigger to your Animator!

        // Calculate dodge direction based on camera and input
        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;
        forward.y = 0f; right.y = 0f;
        forward.Normalize(); right.Normalize();

        Vector3 dodgeDirection = (forward * movement.y + right * movement.x).normalized;

        // If no WASD input, dodge forwards
        if (dodgeDirection.sqrMagnitude < 0.1f)
        {
            dodgeDirection = transform.forward;
        }

        // Snap the player model to face the dodge direction instantly
        transform.rotation = Quaternion.LookRotation(dodgeDirection);

        float elapsed = 0f;
        while (elapsed < dodgeDuration)
        {
            activeDodgeVelocity = dodgeDirection * dodgeSpeed;
            elapsed += Time.deltaTime;
            yield return null;
        }

        activeDodgeVelocity = Vector3.zero;
        gameStateController.SetDodgingState(false);
    }

    private void HandleAimingVisualOffset()
    {
        if (visualRoot == null)
        {
            return;
        }

        bool isAiming = playerAction != null && playerAction.IsHoldingBowPose;

        Quaternion targetLocalRotation = defaultVisualLocalRotation;

        if (isAiming)
        {
            targetLocalRotation = defaultVisualLocalRotation * Quaternion.Euler(0f, aimingVisualYawOffset, 0f);

            visualRoot.localRotation = Quaternion.Slerp(
            visualRoot.localRotation,
            targetLocalRotation,
            aimingVisualTurnSpeed * Time.deltaTime
            );
        }
        else
        {
            visualRoot.localRotation = Quaternion.Slerp(
                visualRoot.localRotation,
                targetLocalRotation,
                aimingVisualReturnTurnSpeed * Time.deltaTime
            );
        }
    }
    // ADD THIS PUBLIC METHOD to trigger the lunge from other scripts
    public void ApplyAttackLunge()
    {
        // Push the player strictly in the direction their model is currently facing
        lungeVelocity = transform.forward * attackLungeForce;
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

        // SPEED OVERRIDE LOGIC
        // SPEED OVERRIDE LOGIC
        if (playerAction != null && playerAction.IsAimingBow)
        {
            // Archery style: Keep the player mobile so they can strafe while aiming
            currentSpeed = walkSpeed; 
            
            // Optional: If you ever want a specific speed just for aiming, 
            // you could add a new variable like 'aimMoveSpeed' later!
        }
        else if (gameStateController != null && gameStateController.IsAttacking)
        {
            // Valheim style: Melee attacks make you sluggish and heavy
            currentSpeed = attackMoveSpeed; 
        }
        else if (gameStateController != null && gameStateController.CanSprintAndWalk)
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

        // --- NEW SPLIT ROTATION LOGIC ---
        if (playerAction != null && playerAction.IsAimingBow)
        {
            // 1. ARCHERY MODE: Always force the player to face the crosshair
            Vector3 aimDirection = cameraTransform.forward; 
            aimDirection.y = 0f; // Keep them from tilting up/down into the floor
            
            if (aimDirection.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(aimDirection.normalized);
                // Use a slightly smoother/slower lerp so the "sideways" stance feels planted
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, 
                    targetRotation, 
                    rotationSpeed * 2f * Time.deltaTime
                );
            }

            /* OLD
            if (moveDirection.sqrMagnitude > 0.01f)
            {
                animationSpeed = currentSpeed / sprintSpeed; 
                moveDirection.Normalize();
            }
            */

            // NEW:
            if (moveDirection.sqrMagnitude > 0.01f)
            {
                animationSpeed = currentSpeed / sprintSpeed; 
                
                // --- THE FIX ---
                Vector3 worldMoveDir = moveDirection.normalized;
                float inputMag = movement.magnitude; // Use input magnitude for smooth starts/stops

                // Project world movement onto the offset visualRoot's axes
                float animMoveX = Vector3.Dot(worldMoveDir, visualRoot.right) * inputMag;
                float animMoveY = Vector3.Dot(worldMoveDir, visualRoot.forward) * inputMag;

                animator.SetFloat("MoveX", animMoveX, 0.1f, Time.deltaTime);
                animator.SetFloat("MoveY", animMoveY, 0.1f, Time.deltaTime);

                moveDirection.Normalize();
            }
            else
            {
                // Dampen back to idle when input stops
                animator.SetFloat("MoveX", 0f, 0.1f, Time.deltaTime);
                animator.SetFloat("MoveY", 0f, 0.1f, Time.deltaTime);
            }

        }
        else if (moveDirection.sqrMagnitude > 0.01f)
        {
            // 2. MELEE / LOCOMOTION MODE: Rotate towards WASD, but strictly lock if attacking
            animationSpeed = currentSpeed / sprintSpeed; 
            moveDirection.Normalize();
            
            if (gameStateController != null && !gameStateController.IsAttacking)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime
                );
            }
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

        if (gameStateController != null && gameStateController.CanJump)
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
