using System;
using System.Collections.Generic;
using UnityEngine;

public partial class PlayerInventory
{
    [Serializable]
    public sealed class ItemWorldPrefab
    {
        public ItemType item;
        public GameObject prefab;
    }

    [Header("Prefabs 3D para Drop no Chão")]
    public GameObject defaultDropPrefab;
    public float defaultDropScale = 85f;
    public List<ItemWorldPrefab> itemDropPrefabs = new List<ItemWorldPrefab>();

    public bool DropItemFromBackpack(ItemType item, int amount = 1)
    {
        if (item == ItemType.Key || amount <= 0) return false;
        if (!TryConsumeItems(new Dictionary<ItemType, int> { { item, amount } }))
            return false;

        SpawnDroppedItem(item, amount);
        return true;
    }

    public bool DropItemFromEquipment(int slotIndex, int amount = 1)
    {
        if (slotIndex < 0 || slotIndex >= EquipmentSlotCount || amount <= 0) return false;
        ItemType? item = equippedItems[slotIndex];
        if (!item.HasValue || item.Value == ItemType.Key) return false;

        int toDrop = Mathf.Min(amount, equippedQuantities[slotIndex]);
        equippedQuantities[slotIndex] -= toDrop;
        if (equippedQuantities[slotIndex] <= 0)
        {
            equippedItems[slotIndex] = null;
            equippedQuantities[slotIndex] = 0;
        }

        OnInventoryChanged?.Invoke();
        SpawnDroppedItem(item.Value, toDrop);
        return true;
    }

    private void SpawnDroppedItem(ItemType item, int amount)
    {
        var def = ItemDatabase.Get(item);
        GameObject prefabToSpawn = (def != null && def.worldDropPrefab != null) ? def.worldDropPrefab : defaultDropPrefab;

        if (prefabToSpawn == defaultDropPrefab)
        {
            foreach (var entry in itemDropPrefabs)
            {
                if (entry != null && entry.item == item && entry.prefab != null)
                {
                    prefabToSpawn = entry.prefab;
                    break;
                }
            }
        }

        Vector3 dropPos = transform.position + transform.forward * 150f + Vector3.up * 80f;
        GameObject droppedObj;

        if (prefabToSpawn != null)
        {
            droppedObj = Instantiate(prefabToSpawn, dropPos, Quaternion.identity);
        }
        else
        {
            droppedObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            droppedObj.transform.position = dropPos;
            droppedObj.transform.localScale = Vector3.one * defaultDropScale;
        }

        Collider playerCol = GetComponentInChildren<Collider>();
        Collider itemSolidCol = droppedObj.GetComponent<Collider>();
        if (playerCol != null && itemSolidCol != null)
        {
            Physics.IgnoreCollision(playerCol, itemSolidCol, true);
        }

        Rigidbody rb = droppedObj.GetComponent<Rigidbody>();
        if (rb == null) rb = droppedObj.AddComponent<Rigidbody>();
        rb.mass = 50f;
        rb.linearDamping = 2f;
        rb.angularDamping = 5f;
        rb.AddForce(transform.forward * 120f + Vector3.up * 50f, ForceMode.Impulse);

        SphereCollider pickupTrigger = droppedObj.AddComponent<SphereCollider>();
        pickupTrigger.isTrigger = true;
        pickupTrigger.radius = 2.2f;

        CollectableItem collectable = droppedObj.GetComponent<CollectableItem>();
        if (collectable == null) collectable = droppedObj.AddComponent<CollectableItem>();

        collectable.itemType = item;
        collectable.quantity = amount;
        collectable.effectType = CollectableItem.ItemEffectType.Nenhum;
    }

    // MUDANÇA AQUI: Retorna o índice do slot, ou -1 se não achou
    public int EquipFromBackpackToFirstFreeSlot(ItemType item)
    {
        // Procura pilha existente com espaço
        for (int i = 0; i < EquipmentSlotCount; i++)
        {
            if (equippedItems[i] == item && equippedQuantities[i] < GetEquipmentStackLimit(item))
            {
                if (TrySetEquippedItem(i, item)) return i;
            }
        }
        // Procura slot vazio
        for (int i = 0; i < EquipmentSlotCount; i++)
        {
            if (!equippedItems[i].HasValue)
            {
                if (TrySetEquippedItem(i, item)) return i;
            }
        }
        return -1;
    }
}