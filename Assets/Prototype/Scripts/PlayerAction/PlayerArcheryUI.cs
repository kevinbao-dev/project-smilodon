using UnityEngine;
using UnityEngine.UI;

public class PlayerArcheryUI : MonoBehaviour
{
    [SerializeField] private Slider chargeBar;

    public void SetArcheryUIVisible(bool isVisible)
    {
        chargeBar.gameObject.SetActive(isVisible);
        if (!isVisible) chargeBar.value = 0f;
    }

    public void UpdateChargeBar(float currentCharge, float maxCharge)
    {
        chargeBar.value = Mathf.Clamp01(currentCharge / maxCharge);
    }
}