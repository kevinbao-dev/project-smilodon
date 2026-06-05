using TMPro;
using UnityEngine;

public class BiomeDebugUI : MonoBehaviour
{
    [SerializeField] private BiomeController biomeController;
    [SerializeField] private TextMeshProUGUI biomeText;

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

    private void Start()
    {
        Refresh();
    }

    private void HandleBiomeChanged(BiomeData biome)
    {
        Refresh();
    }

    private void Refresh()
    {
        if (biomeText == null || biomeController == null)
        {
            return;
        }

        BiomeData currentBiome = biomeController.CurrentBiome;

        if (currentBiome == null)
        {
            biomeText.text = "Current Biome: Unknown";
            return;
        }

        biomeText.text =
            $"Current Biome: {currentBiome.displayName}\n" +
            $"Biome Level: {currentBiome.biomeLevel}";
    }
}