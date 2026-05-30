using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuUI : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "SabreScene";

    public static bool ShouldLoadSave{ get; private set; }

    public void NewGame()
    {
        ShouldLoadSave = false;
        SceneManager.LoadScene(gameSceneName);
    }

    public void LoadGame()
    {
        ShouldLoadSave = true;
        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}