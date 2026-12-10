using System.IO;
using UnityEngine;

public static class SettingsManager
{
    private static SettingsData _current;
    public static SettingsData Current
    {
        get
        {
            if (_current == null) LoadSettings();
            return _current;
        }
    }

    private static string FilePath => Path.Combine(Application.persistentDataPath, "settings.json");

    public static void LoadSettings()
    {
        if (File.Exists(FilePath))
            _current = JsonUtility.FromJson<SettingsData>(File.ReadAllText(FilePath));
        else
            _current = new SettingsData();

        ApplySettings();
    }

    public static void SaveSettings()
    {
        ApplySettings();
        File.WriteAllText(FilePath, JsonUtility.ToJson(Current, true));
    }

    public static void ApplySettings()
    {
        AudioListener.volume = Current.masterVolume;
    }
}