using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class PlayFromMainMenu
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string MenuPath = "Tools/Pumpio/Play Always From MainMenu";
    private const string PrefKey = "Pumpio.PlayAlwaysFromMainMenu";

    static PlayFromMainMenu()
    {
        EditorApplication.delayCall += ApplyPreference;
    }

    static void ApplyPreference()
    {
        bool enabled = EditorPrefs.GetBool(PrefKey, true);
        Menu.SetChecked(MenuPath, enabled);
        EditorSceneManager.playModeStartScene = enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath) : null;
    }

    [MenuItem(MenuPath)]
    static void ToggleEnabled()
    {
        bool enabled = !EditorPrefs.GetBool(PrefKey, true);
        EditorPrefs.SetBool(PrefKey, enabled);
        ApplyPreference();
    }

    [MenuItem(MenuPath, true)]
    static bool ToggleEnabledValidate()
    {
        Menu.SetChecked(MenuPath, EditorPrefs.GetBool(PrefKey, true));
        return true;
    }
}
