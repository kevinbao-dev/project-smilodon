using UnityEngine;

[System.Serializable]
public class ArmorVisualSlot
{
    public ArmorType armorType;
    public Transform visualParent;

    private GameObject currentVisual;

    public void Clear()
    {
        if (currentVisual == null) return;

        Object.Destroy(currentVisual);
        currentVisual = null;
    }

    public void SpawnArmor(GameObject prefab)
    {
        Debug.Log("Trying to spawn armor : " + prefab.name);
        if (prefab == null || visualParent == null) return;

        currentVisual = Object.Instantiate(prefab, visualParent);
    }
}