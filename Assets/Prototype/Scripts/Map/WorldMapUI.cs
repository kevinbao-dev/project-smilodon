using UnityEngine;

public class WorldMapUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The parent GameObject containing the map background, RawImage, etc.")]
    [SerializeField] private GameObject mapContainer;

    private void Start()
    {
        // Ensure it starts closed
        if (mapContainer != null)
        {
            mapContainer.SetActive(false);
        }
    }

    public void OpenMap()
    {
        if (mapContainer != null)
        {
            mapContainer.SetActive(true);
        }
    }

    public void CloseMap()
    {
        if (mapContainer != null)
        {
            mapContainer.SetActive(false);
        }
    }
}