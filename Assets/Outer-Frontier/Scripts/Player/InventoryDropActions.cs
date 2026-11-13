/// Novo inv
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
            droppedObj.transform.localScale = Vector3.one * defaultDropScale; // Tamanho ideal na escala do mapa
        }

        // Ignora empurrão físico entre o Player e o item dropado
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

        // Trigger grande ao redor do item para facilitar a coleta
        SphereCollider pickupTrigger = droppedObj.AddComponent<SphereCollider>();
        pickupTrigger.isTrigger = true;
        pickupTrigger.radius = 2.2f;

        PickableItem pickable = droppedObj.GetComponent<PickableItem>();
        if (pickable == null) pickable = droppedObj.AddComponent<PickableItem>();
        pickable.itemType = item;

        var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        string[] possibleNames = { "amount", "quantity", "count", "value" };
        foreach (string fieldName in possibleNames)
        {
            var field = typeof(PickableItem).GetField(fieldName, flags);
            if (field != null)
            {
                if (field.FieldType == typeof(int)) { field.SetValue(pickable, amount); break; }
                if (field.FieldType == typeof(float)) { field.SetValue(pickable, (float)amount); break; }
            }
        }
    }

    public bool EquipFromBackpackToFirstFreeSlot(ItemType item)
    {
        for (int i = 0; i < EquipmentSlotCount; i++)
        {
            if (equippedItems[i] == item && equippedQuantities[i] < GetEquipmentStackLimit(item))
                return TrySetEquippedItem(i, item);
        }
        for (int i = 0; i < EquipmentSlotCount; i++)
        {
            if (!equippedItems[i].HasValue)
                return TrySetEquippedItem(i, item);
        }
        return false;
    }
}