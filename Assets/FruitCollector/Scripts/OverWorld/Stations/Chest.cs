using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D), typeof(Animator))]
public sealed class Chest : MonoBehaviour, IInteractable
{
    public static readonly int ANIMATOR_OPENED_HASH = Animator.StringToHash("Opened");

    [SerializeField] private string chestId = "chest_01";

    [Header("Ajustes del Inventario del Cofre")]
    [SerializeField] private int maxSlots = 10;

    [Header("Contenido del Cofre")]
    [SerializeField] private List<InventorySlot> slots = new List<InventorySlot>();

    private EInteractionState InteractionState;
    private Collider2D triggerCollider;
    private Animator animator;

    public string ChestId => chestId;
    public List<InventorySlot> Slots => slots;

    private void Awake()
    {
        triggerCollider = GetComponent<Collider2D>();
        triggerCollider.isTrigger = true;
        animator = GetComponent<Animator>();
    }

    public void Interact(IInteractor interactor)
    {
        if (interactor == null)
        {
            return;
        }

        PlayerInventory playerInventory = interactor.Transform.GetComponent<PlayerInventory>();

        
        if (!animator.GetBool(ANIMATOR_OPENED_HASH))
        {
            Open(playerInventory);
        }
        else 
        {
            Close();
        }
    }

    private void Open(PlayerInventory playerInventory)
    {
        InteractionState = EInteractionState.INTERACTING;
        animator.SetBool(ANIMATOR_OPENED_HASH, true);

        
        if (playerInventory != null && playerInventory.Slots.Count > 0)
        {
            Debug.Log("Depositando las frutas del jugador en el cofre...");

            foreach (var slot in playerInventory.Slots)
            {
                
                if (slots.Count < maxSlots)
                {
                    slots.Add(new InventorySlot(slot.fruitId, slot.amount));
                }
                else
                {
                    Debug.LogWarning("El cofre está lleno. Se han perdido algunas frutas.");
                    break;
                }
            }

            
            playerInventory.Slots.Clear();
        }
    }

    private void Close()
    {
        InteractionState = EInteractionState.FINISHED;
        animator.SetBool(ANIMATOR_OPENED_HASH, false);

    }

    public EInteractionState GetInteractionState()
    {
        return InteractionState;
    }
}