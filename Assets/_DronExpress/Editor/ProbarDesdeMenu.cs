#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// DronExpress → Jugar desde el Menu: da al Play empezando por la escena Menu,
/// sin cerrar ni guardar la escena que tengas abierta.
/// </summary>
[InitializeOnLoad]
public static class ProbarDesdeMenu
{
    private const string EscenaMenu = "Assets/_DronExpress/Escenas/Menu.unity";

    static ProbarDesdeMenu()
    {
        // Al salir del Play se vuelve al comportamiento normal (Play en la escena abierta).
        EditorApplication.playModeStateChanged += estado =>
        {
            if (estado == PlayModeStateChange.EnteredEditMode)
                EditorSceneManager.playModeStartScene = null;
        };
    }

    [MenuItem("DronExpress/Jugar desde el Menu", false, 100)]
    public static void Jugar()
    {
        SceneAsset menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(EscenaMenu);
        if (menu == null)
        {
            EditorUtility.DisplayDialog("DronExpress", "No encuentro " + EscenaMenu, "Vale");
            return;
        }
        EditorSceneManager.playModeStartScene = menu;
        EditorApplication.isPlaying = true;
    }
}
#endif
