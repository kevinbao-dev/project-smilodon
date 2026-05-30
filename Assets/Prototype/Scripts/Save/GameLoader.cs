using UnityEngine;

public class GameLoader : MonoBehaviour
{
    [SerializeField] private SaveController saveController;

    private void Start()
    {
        if (MainMenuUI.ShouldLoadSave)
        {
            saveController.LoadGame();
        }
    }
}