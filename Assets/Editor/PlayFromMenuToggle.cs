using UnityEditor;
using UnityEditor.SceneManagement;

// Editor-only. Lives in an Editor folder, so it is never compiled into a player build.
// Toggle: Tools > Start Play at Menu. The setting is stored per machine in EditorPrefs.
// See docs/PlayFromMenuToggle.md.
[InitializeOnLoad]
public static class PlayFromMenuToggle
{
    const string MenuPath = "Tools/Start Play at Menu";
    const string PrefKey = "ChatVsAndStreamer.PlayStartsAtMenu";
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";

    static PlayFromMenuToggle()
    {
        // Runs on editor load and after every script reload, so the setting survives both.
        Apply();
    }

    // On by default, so a fresh checkout starts Play at the menu.
    static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, true);
        set => EditorPrefs.SetBool(PrefKey, value);
    }

    [MenuItem(MenuPath)]
    static void Toggle()
    {
        Enabled = !Enabled;
        Apply();
    }

    [MenuItem(MenuPath, true)]
    static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }

    static void Apply()
    {
        // Setting playModeStartScene to null restores the default: Play starts the scene currently open.
        if (!Enabled)
        {
            EditorSceneManager.playModeStartScene = null;
            return;
        }

        var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath);
        EditorSceneManager.playModeStartScene = menu;
    }
}
