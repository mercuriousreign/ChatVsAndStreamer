using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class DotEnvEditorLoader
{
    static DotEnvEditorLoader()
    {
        Load();
    }

    [MenuItem("Tools/Reload .env")]
    public static void Load()
    {
        // Looks for .env in the project root (one level above Assets/)
        string envPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ".env");

        if (!File.Exists(envPath)) return;

        foreach (string line in File.ReadAllLines(envPath))
        {
            string trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#")) continue;

            string[] parts = trimmed.Split(new[] { '=' }, 2);
            if (parts.Length != 2) continue;

            string key = parts[0].Trim();
            string value = parts[1].Trim().Trim('"', '\'');

            Environment.SetEnvironmentVariable(key, value);
        }
    }
}

