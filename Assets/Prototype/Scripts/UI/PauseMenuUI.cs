using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenuUI : MonoBehaviour
{
    [SerializeField] private GameObject pauseMenuRoot;
    [SerializeField] private GameObject settingsPanelRoot;
    [SerializeField] private GameStateController gameStateController;
    
    public bool IsPaused {get; private set; }

    private void Awake()
    {
        pauseMenuRoot.SetActive(false);
        if (settingsPanelRoot != null)
        {
            settingsPanelRoot.SetActive(false);
        }
    }

    public void TogglePause()
    {
        if (IsPaused)
        {
            Resume();
        }
        else
        {
            Resume();
        }
    }

    public void Resume()
    {
        IsPaused = false;

        pauseMenuRoot.SetActive(false);
        if (settingsPanelRoot != null)
        {
            settingsPanelRoot.SetActive(false);
        }

        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void Continue()
    {
        Resume();
    }

    public void OpenSettings()
    {
        if (settingsPanelRoot == null) return;

        pauseMenuRoot.SetActive(false);
        settingsPanelRoot.SetActive(true);
    }

    public void BackToPauseMenu()
    {
        if (settingsPanelRoot != null)
        {
            settingsPanelRoot.SetActive(false);
        }

        pauseMenuRoot.SetActive(true);
    }

    public void SaveGame()
    {
        Debug.Log("save game requested");
        //TODO: SaveSystem.SaveGame();
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        //TODO: Implement main menu page
        //SceneManager.LoadScene("MainMen")
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();

    //TODO: Remove this?
    #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
    #endif
    }

}