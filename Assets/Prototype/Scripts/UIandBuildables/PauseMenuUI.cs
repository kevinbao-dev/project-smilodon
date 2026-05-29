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
        // Time.timeScale = 1f;
        //TODO: Replace with actual main menu scene manager;
        Debug.Log("Exit to main menu requested");
        // SceneManager.LoadScene("MainMenu");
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