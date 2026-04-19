using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class InventorySlot
{
    public string fruitId;
    public int amount;

    public InventorySlot()
    {

    }

    public InventorySlot(string id, int initialAmount)
    {
        fruitId = id;
        amount = initialAmount;
    }
}

[DisallowMultipleComponent]
public sealed class PlayerInventory : MonoBehaviour, IStorable
{
    [Header("Ajustes del Inventario")]
    [SerializeField] private int maxSlots = 10;      
    [SerializeField] private int maxStackSize = 5;   

    [Header("inventario")]
    [SerializeField] private List<InventorySlot> slots = new List<InventorySlot>();


    
    public List<InventorySlot> Slots => slots;

    public void Store(IPickable item)
    {
        
        foreach (var slot in slots)
        {
            if (slot.fruitId == item.Id && slot.amount < maxStackSize)
            {
                slot.amount++;
                Debug.Log($"Apilado: {item.DisplayName}. Cantidad: {slot.amount}");
                return; 
            }
        }

       
        if (slots.Count < maxSlots)
        {
            slots.Add(new InventorySlot(item.Id, 1));
            Debug.Log($"Nuevo hueco creado para: {item.DisplayName}");
            return; 
        }

        
        Debug.LogWarning($"Inventario lleno. No se puede recoger: {item.DisplayName}");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null) return;

        if (!other.TryGetComponent<IPickable>(out var pickable))
            return;

        pickable.Pick(this);
    }
}
