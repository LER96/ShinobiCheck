using UnityEngine.SceneManagement;

/// <summary>Moves between the dojo and the levels.</summary>
public static class SceneFlow
{
    public const string Dojo = "Dojo";

    public static void Load(string scene)
    {
#if UNITY_EDITOR
        // Works in the editor even when the scene is missing from the build list.
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            $"Assets/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene);
#endif
    }
}
