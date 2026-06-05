using System;
using UnityEngine;

public class BiomeController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private WorldGenerationController worldGenerationController;
    [SerializeField] private PlayerDiscoveryController playerDiscoveryController;

    [Header("Check Settings")]
    [SerializeField] private float checkInterval = 0.5f;

    private BiomeData currentBiome;
    private BiomeData previousBiome;
    private float checkTimer;

    public BiomeData CurrentBiome => currentBiome;
    public BiomeData PreviousBiome => previousBiome;

    public event Action<BiomeData> OnBiomeChanged;

    private void Start()
    {
        CheckCurrentBiome(forceNotify: true);
    }

    private void Update()
    {
        checkTimer += Time.deltaTime;

        if (checkTimer >= checkInterval)
        {
            checkTimer = 0f;
            CheckCurrentBiome(forceNotify: false);
        }
    }

    private void CheckCurrentBiome(bool forceNotify)
    {
        if (playerTransform == null || worldGenerationController == null)
        {
            return;
        }

        BiomeData biomeAtPlayer = worldGenerationController.GetBiomeAt(playerTransform.position);

        if (biomeAtPlayer == null)
        {
            return;
        }

        bool biomeChanged = biomeAtPlayer != currentBiome;

        if (!biomeChanged && !forceNotify)
        {
            return;
        }

        previousBiome = currentBiome;
        currentBiome = biomeAtPlayer;

        OnBiomeChanged?.Invoke(currentBiome);

        if (playerDiscoveryController != null)
        {
            playerDiscoveryController.TryDiscoverBiome(currentBiome);
        }
    }
}