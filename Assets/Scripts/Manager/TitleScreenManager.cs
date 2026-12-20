using UnityEngine;
using UnityEngine.SceneManagement;

/*
    Handles all UI buttons and initialization on the TitleScreen
*/
public class TitleScreenManager : MonoBehaviour
{
    private void Awake()
    {
        if (Manager.Instance == null && GameObject.Find("Manager") == null)
        {
            GameObject manager = new GameObject("Manager");
            manager.AddComponent<Manager>();
        }
    }

    public void StartGame()
    {
        if (Manager.Instance != null)
        {
            Manager.Instance.LoadSaveData(null);
            Manager.Instance.InitializeResources();
            Manager.Instance.GiveStarterDeck();
        }

        SceneManager.LoadScene("CardCreator");
    }

    public void LoadGame()
    {
        SaveSystem.LoadGame();
        SceneManager.LoadScene("CardCreator");
    }

    public void ExitGame()
    {
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
}