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
        {
            string json = File.ReadAllText(FilePath);
            _current = JsonUtility.FromJson<SettingsData>(json) ?? new SettingsData();
            if (!json.Contains("\"keyVolume\"")) _current.keyVolume = _current.sfxVolume;
            _current.keyVolume = Mathf.Clamp01(_current.keyVolume);
        }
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