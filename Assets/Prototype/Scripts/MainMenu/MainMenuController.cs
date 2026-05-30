using UnityEngine;

public class MainMenuController : MonoBehaviour {
    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}