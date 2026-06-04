using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using System;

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

    private PlayerInputActions playerInputActions;
    private PlayerInventory playerInventory;
    private PlayerInventoryUI playerInventoryUI;
    private PlayerInteractor playerInteractor;
    private CreatureIdentity playerCreatureIdentity;
    private bool isInventoryOpen;
    private bool isPrimaryActionExecuting;

    private Coroutine primaryActionRoutine;


    //TODO: Refactor input logic to use gamestatecontroller.
    private void Awake()
    {
        playerInputActions = new PlayerInputActions();
        playerInventory = GetComponent<PlayerInventory>();
        playerInteractor = GetComponent<PlayerInteractor>();
        playerInventoryUI = GetComponent<PlayerInventoryUI>();
        playerCombatController = GetComponent<PlayerCombatController>();
        playerStamina = GetComponent<PlayerStamina>();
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

            playerInputActions.Player.RightClick.performed += ctx =>
            {
                HandleSecondaryAction();
            };
        }
    }

    private void TryPrimaryAction()
    {
        if (isInventoryOpen || isPrimaryActionExecuting)
        {
            return;
        }

        InventorySlot selectedSlot = playerInventory.GetSelectedHotbarSlot();

        int attackStaminaCost = defaultAttackCost;
        if (selectedSlot != null && !selectedSlot.IsEmpty)
        {
            if (selectedSlot.itemData != null)
            {
                ItemType type = selectedSlot.itemData.itemType;
                if (type == ItemType.Material) return;

                if (type == ItemType.Food)
                {
                    int index = playerInventory.GetSelectedHotbarIndex();
                    playerInventoryUI.TryConsumeFoodFromSlot(playerInventory, index);
                    return;
                }
                
                if (type == ItemType.Weapon || type == ItemType.Axe || type == ItemType.Pickaxe)
                {   
                    attackStaminaCost = selectedSlot.itemData.weaponData.staminaCost;
                }
            }
        }

        if (playerStamina != null && playerStamina.TryUseStamina(attackStaminaCost))
        {
            primaryActionRoutine = StartCoroutine(PrimaryActionRoutine());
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
        InventorySlot selectedSlot = playerInventory.GetSelectedHotbarSlot();
        int damage = playerCombatController.CalculateOutgoingDamage();

        DamageInfo damageInfo = new DamageInfo(
            damage: damage,
            attackerIdentity: playerCreatureIdentity,
            //TODO: Calcualte actualy raycast / contact point
            hitPoint: transform.position
        );
        foreach (IPrimaryActionTarget target in targets)
        {
            target.OnPrimaryAction(damageInfo, selectedSlot);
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

    public void EndAttack()
    {
        isPrimaryActionExecuting = false;
    }
}
