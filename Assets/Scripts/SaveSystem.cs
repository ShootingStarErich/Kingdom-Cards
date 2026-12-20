using System.IO;
using UnityEngine;

/*
    Static helper class to save and load player progress via JSON
*/
public static class SaveSystem
{
    private static string SavePath => Path.Combine(Application.persistentDataPath, "savegame.json");

    public static void SaveGame()
    {
        if (Manager.Instance == null)
        {
            Debug.LogWarning("Kein Manager gefunden zum Speichern!");
            return;
        }

        PlayerSaveData data = Manager.Instance.CreateSaveData();
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SavePath, json);

        Debug.Log("Spielstand gespeichert unter: " + SavePath);
    }

    public static void LoadGame()
    {
        if (Manager.Instance == null)
        {
            Debug.LogWarning("Kein Manager gefunden zum Laden!");
            return;
        }

        if (File.Exists(SavePath))
        {
            string json = File.ReadAllText(SavePath);
            PlayerSaveData data = JsonUtility.FromJson<PlayerSaveData>(json);
            Manager.Instance.LoadSaveData(data);
            Debug.Log("Spielstand geladen.");
        }
        else
        {
            Debug.Log("Kein Spielstand gefunden. Starte mit neuem Profil.");
            Manager.Instance.LoadSaveData(null);
            Manager.Instance.GiveStarterDeck();
        }
    }
}