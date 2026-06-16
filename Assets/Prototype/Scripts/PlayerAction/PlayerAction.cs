using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using System;
using Unity.Cinemachine;

public class PlayerAction : MonoBehaviour
{
    [SerializeField] private Animator animator;
    //TODO: decide if needed? cooldown is currently determine by primary action coroutine completion
    //[SerializeField] private float primaryActionCooldown = 1f;
    [SerializeField] private AttackHitbox attackHitbox;
    [SerializeField] private float attackDuration = 0.75f;
    [SerializeField] private GameStateController gameStateController;
    [SerializeField] private PlayerCombatController playerCombatController;
    [SerializeField] private PlayerStamina playerStamina;
    
    [Header("Player Action Cost")]
    [SerializeField] private int defaultAttackCost = 5;

    [Header("Game Feel")]
    [SerializeField] private CinemachineImpulseSource impulseSource;

    [Header("Ranged")]
    [SerializeField] private Transform arrowSpawnPoint; // An empty GameObject at the player's left hand
    [SerializeField] private Transform cameraTransform; // To know where we are looking
    [SerializeField] private PlayerArcheryUI archeryUI; 

    private bool isDrawingBow = false;
    private float currentDrawTime = 0f;

    private PlayerInputActions playerInputActions;
    private PlayerInventory playerInventory;
    private PlayerInventoryUI playerInventoryUI;
    private PlayerInteractor playerInteractor;
    private CreatureIdentity playerCreatureIdentity;
    private bool isInventoryOpen;
    private bool isPrimaryActionExecuting;
    private int currentComboIndex = 0;
    private bool canChainCombo = false;

    private Coroutine primaryActionRoutine;
    private PlayerMovement playerMovement;

    public bool IsAimingBow => isDrawingBow;
    private bool isHoldingBowPose = false;
    public bool IsHoldingBowPose => isDrawingBow || isHoldingBowPose;

    //TODO: Refactor input logic to use gamestatecontroller.
    private void Awake()
    {
        playerInputActions = new PlayerInputActions();
        playerInventory = GetComponent<PlayerInventory>();
        playerInteractor = GetComponent<PlayerInteractor>();
        playerInventoryUI = GetComponent<PlayerInventoryUI>();
        playerCombatController = GetComponent<PlayerCombatController>();
        playerStamina = GetComponent<PlayerStamina>();
        playerMovement = GetComponent<PlayerMovement>();
    }

    private void Start()
    {   
        isPrimaryActionExecuting = false;
        attackHitbox.DisableAttackHitbox();
        playerInventoryUI.OnInventoryOpenChanged += open => isInventoryOpen = open;
    }
    

    private void OnEnable()
    {
        playerInputActions.Enable();
        if (attackHitbox != null)
        {
           attackHitbox.OnHit += HandlePrimaryActionHit; 
        }
    }

    private void OnDisable()
    {
        playerInputActions.Disable();
        if (attackHitbox != null)
        {
            attackHitbox.OnHit -= HandlePrimaryActionHit;
        }

    }
    
    //TODO: Refactor input logic to use gamestatecontroller.
    private void Update()
    {   
        if (gameStateController != null && gameStateController.CanAttack)
        {
            if (playerInputActions.Player.LeftClick.IsPressed())
            {
                TryPrimaryAction();
            }
            // Detect RELEASING the button
            else if (isDrawingBow) 
            {
                ReleaseBowString();
            }

            playerInputActions.Player.RightClick.performed += ctx =>
            {
                HandleSecondaryAction();
            };
        }
    }

    private void TryPrimaryAction()
    {
        // ONLY check for inventory here. Let the rest of the script handle the attack state.
        if (isInventoryOpen)
        {
            return;
        }

        InventorySlot selectedSlot = playerInventory.GetSelectedHotbarSlot();
        int attackStaminaCost = defaultAttackCost;
        WeaponAnimStyle currentStyle = WeaponAnimStyle.Unarmed;
        int maxCombos = 1;

        if (selectedSlot != null && !selectedSlot.IsEmpty && selectedSlot.itemData != null)
        {
            ItemType type = selectedSlot.itemData.itemType;
            if (type == ItemType.Material) return;

            if (type == ItemType.Food)
            {
                // Prevent eating food mid-swing!
                if (!playerInputActions.Player.LeftClick.triggered) return;
                if (isPrimaryActionExecuting) return; 

                int index = playerInventory.GetSelectedHotbarIndex();
                playerInventoryUI.TryConsumeFoodFromSlot(playerInventory, index);
                return;
            }

            if (selectedSlot.itemData.weaponData != null)
            {
                attackStaminaCost = selectedSlot.itemData.weaponData.staminaCost;
                currentStyle = selectedSlot.itemData.weaponData.animStyle;
                maxCombos = selectedSlot.itemData.weaponData.maxComboStrikes;

                WeaponData weapon = selectedSlot.itemData.weaponData;

                if (weapon.isRanged)
                {
                    if (!isDrawingBow)
                    {
                        // Start the draw!
                        isDrawingBow = true;
                        isHoldingBowPose = true;
                        currentDrawTime = 0f;
                        archeryUI.SetArcheryUIVisible(true);
                        
                        animator.SetTrigger("DrawBow");
                        Debug.Log("IsDrawingBow: TRUE");
                        animator.SetBool("IsDrawingBow", true);
                        gameStateController.SetAttackingState(true); // Slow the player down
                    }
                    else
                    {
                        // Continue holding the draw
                        currentDrawTime += Time.deltaTime;
                        archeryUI.UpdateChargeBar(currentDrawTime, weapon.maxDrawTime);
                    }
                    
                    return; // CRITICAL: Stop here so it doesn't run the melee combo code!
                }

                // Combo check 
                if (isPrimaryActionExecuting)
                {
                    // ADD THIS LOG:
                    Debug.Log($"---> CLICK DETECTED: canChainCombo is [{canChainCombo}] | currentComboIndex is [{currentComboIndex}] | maxCombos is [{maxCombos}]");

                    if (canChainCombo && currentComboIndex < maxCombos - 1)
                    {
                        if (playerStamina.TryUseStamina(attackStaminaCost))
                        {
                            currentComboIndex++;
                            ExecuteAttackAnimation(currentStyle, currentComboIndex);
                            canChainCombo = false; 
                        }
                    }
                    
                    return; 
                }

                // First attack in a combo chain OR a weapon type with no combo
                if (playerStamina.TryUseStamina(attackStaminaCost))
                {
                    currentComboIndex = 0;
                    ExecuteAttackAnimation(currentStyle, currentComboIndex);
                }
            }
        }
    }

    private void ReleaseBowString()
    {
        isDrawingBow = false;
        archeryUI.SetArcheryUIVisible(false);
        
        WeaponData bow = playerInventory.GetSelectedHotbarSlot().itemData.weaponData;
        
        // 1. Calculate tension percentage (0.0 to 1.0)
        float drawPercent = Mathf.Clamp01(currentDrawTime / bow.maxDrawTime);
        
        // Optional: Cancel the shot if they barely tapped it
        if (drawPercent < 0.1f)
        {
            EndBowPose(); 
            return; 
        }

        // 2. Calculate the speed
        float finalArrowSpeed = bow.maxArrowSpeed * drawPercent;

        // 3. Calculate the Inaccuracy Spread
        // If they snapshot (low draw percent), multiply the spread to make it wildly inaccurate.
        // If they fully draw (drawPercent = 1.0), it uses the bow's baseline inaccuracy.
        float currentSpread = bow.baseInaccuracy * (1.5f - drawPercent); 

        // 4. Build the randomized trajectory
        // Calculate the true direction from the bow to the raycasted crosshair target
        Vector3 aimDirection = arrowSpawnPoint.position.normalized;
        
        Quaternion randomSpreadRotation = Quaternion.Euler(
            UnityEngine.Random.Range(-currentSpread, currentSpread),
            UnityEngine.Random.Range(-currentSpread, currentSpread),
            0f
        );

        // Apply the random rotation to our perfect trajectory
        Vector3 finalShootDirection = randomSpreadRotation * aimDirection;

        // 5. Fire the Arrow
        GameObject arrow = Instantiate(bow.projectilePrefab, arrowSpawnPoint.position, Quaternion.LookRotation(finalShootDirection));
        
        if (arrow.TryGetComponent(out Rigidbody rb))
        {
            // Use VelocityChange so the mass of the arrow doesn't affect the speed
            rb.AddForce(finalShootDirection * finalArrowSpeed, ForceMode.VelocityChange);
        }

        animator.SetBool("IsDrawingBow", false);
        animator.SetTrigger("ReleaseBow");

        CancelInvoke(nameof(EndBowPose));
        Invoke(nameof(EndBowPose), 1.0f);

        playerStamina.TryUseStamina(bow.staminaCost); // Consume stamina on release
    }

    public void EndBowPose()
    {
        isDrawingBow = false;
        isHoldingBowPose = false;

        animator.SetBool("IsDrawingBow", false);

        if (gameStateController != null)
        {
            gameStateController.SetAttackingState(false);
        }
    }

    private IEnumerator PrimaryActionRoutine()
    {
        isPrimaryActionExecuting = true;
        animator.SetTrigger("Attack");
        yield return new WaitForSeconds(attackDuration);
        isPrimaryActionExecuting = false;
    }

    private void HandlePrimaryActionHit(List<IPrimaryActionTarget> targets)
    {
        Debug.Log($"[2 - PLAYER] Hitbox disabled. Processing {targets.Count} targets.");
        InventorySlot selectedSlot = playerInventory.GetSelectedHotbarSlot();
        int damage = playerCombatController.CalculateOutgoingDamage();

        DamageInfo damageInfo = new DamageInfo(
            damage: damage,
            attackerIdentity: playerCreatureIdentity,
            hitPoint: transform.position
        );
        
        bool hitSomething = false;

        foreach (IPrimaryActionTarget target in targets)
        {
            target.OnPrimaryAction(damageInfo, selectedSlot);
            hitSomething = true;
        }

        // If we successfully hit a tree/enemy, shake the camera!
        if (hitSomething && impulseSource != null)
        {
            impulseSource.GenerateImpulse();
        }
    }
    
    private void HandleSecondaryAction()
    {   
        if (isInventoryOpen)
        {
            return;
        }
        InventorySlot selectedSlot = playerInventory.GetSelectedHotbarSlot();
        if (selectedSlot == null)
        {
            Debug.Log("Use/Interact with Fist");
        }
        else
        {  
            Debug.Log($"Use/Interact with {(selectedSlot.itemData != null ? selectedSlot.itemData.itemName : "FIST")}");
        }
        return;
    }

    public PlayerInventory GetPlayerInventory()
    {
        return playerInventory;
    }

    public void EnableAttackHitbox()
    {
        attackHitbox.EnableAttackHitbox();
    }

    public void DisableAttackHitbox()
    {
        attackHitbox.DisableAttackHitbox();
    }

    private void ExecuteAttackAnimation(WeaponAnimStyle style, int comboIndex)
    {
        isPrimaryActionExecuting = true;
        Debug.Log($"Sending to Animator -> WeaponStyle: {(int)style} | ComboIndex: {comboIndex}");
        
        // 1. Lock movement
        if (gameStateController != null)
        {
            gameStateController.SetAttackingState(true);
        }
        
        // TRIGGER THE LUNGE
        //TODO: configure dependant on weapon
        if (playerMovement != null)
        {
            playerMovement.ApplyAttackLunge();
        }
    
        // 2. Play animation
        animator.SetInteger("WeaponStyle", (int)style);
        animator.SetInteger("ComboIndex", comboIndex);
        animator.SetTrigger("Attack");
        
        // SAFETY NET: Force unlock everything after 2 seconds just in case 
        // the animation event fails to fire for any reason.
        CancelInvoke(nameof(ForceResetAttackState)); 
        Invoke(nameof(ForceResetAttackState), 2.0f); 
    }

    // ADD THIS METHOD:
    private void ForceResetAttackState()
    {
        if (isPrimaryActionExecuting)
        {
            Debug.LogWarning("Safety Net Triggered: EndAttack event was missed!");
            EndAttack(); 
        }
    }

    public void OpenComboWindow()
    {
        canChainCombo = true;
    }

    public void EndAttack() // Fired by your AnimationEventRelay
    {
        isPrimaryActionExecuting = false;
        canChainCombo = false;
        currentComboIndex = 0;
        DisableAttackHitbox();
        
        // 3. Unlock movement
        if (gameStateController != null)
        {
            gameStateController.SetAttackingState(false);
        }
    }
}
