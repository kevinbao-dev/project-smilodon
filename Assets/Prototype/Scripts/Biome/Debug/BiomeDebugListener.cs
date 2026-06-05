using UnityEngine;

public class BiomeDebugListener : MonoBehaviour
{
    [SerializeField] private BiomeController biomeController;

    private void OnEnable()
    {
        if (biomeController != null)
        {
            biomeController.OnBiomeChanged += HandleBiomeChanged;
        }
    }

    private void OnDisable()
    {
        if (biomeController != null)
        {
            biomeController.OnBiomeChanged -= HandleBiomeChanged;
        }
    }

    private void HandleBiomeChanged(BiomeData biome)
    {
        Debug.Log($"Entered biome: {biome.displayName}");
    }
}