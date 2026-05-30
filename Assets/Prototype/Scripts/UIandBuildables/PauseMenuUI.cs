using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenuUI : MonoBehaviour
{
    [SerializeField] private GameObject pauseMenuRoot;
    [SerializeField] private GameObject settingsPanelRoot;
    [SerializeField] private GameStateController gameStateController;
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    
    public bool IsPaused {get; private set; }

    private void Awake()
    {
        if (pauseMenuRoot != null)
            pauseMenuRoot.SetActive(false);
        
        if (settingsPanelRoot !=  null)
            settingsPanelRoot.SetActive(false);
    }

    public void OpenPauseMenu()
    {   
        if (pauseMenuRoot != null)
        {
            pauseMenuRoot.SetActive(true);
        } 
        
        if (settingsPanelRoot !=  null)
            settingsPanelRoot.SetActive(false);
    }

    public void ClosePauseMenu()
    {
        if (pauseMenuRoot != null)
            pauseMenuRoot.SetActive(false);
        
        if (settingsPanelRoot !=  null)
            settingsPanelRoot.SetActive(false);
    }

    public void Continue()
    {
        ClosePauseMenu();

        if (gameStateController != null)
            gameStateController.ReturnToGameplay();
    }

    public void OpenSettings()
    {
        if (pauseMenuRoot != null)
            pauseMenuRoot.SetActive(false);
        
        if (settingsPanelRoot !=  null)
            settingsPanelRoot.SetActive(true);
    }

    public void CloseSettings()
    {
        if (pauseMenuRoot != null)
            pauseMenuRoot.SetActive(true);
        
        if (settingsPanelRoot !=  null)
            settingsPanelRoot.SetActive(false);
    }

    public void SaveGame()
    {
        if (gameStateController != null)
        {
            gameStateController.RequestSaveGame();
        }
    }

    public void ReturnToMainMenu()
    {   
        SaveGame();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif   
    }
}