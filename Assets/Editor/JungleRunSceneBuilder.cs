using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class JungleRunSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/JungleRunDemo.unity";
    private const string OpenedKey = "JungleRun2D.InitialSceneChecked";

    static JungleRunSceneBuilder()
    {
        if (!Application.isBatchMode && !SessionState.GetBool(OpenedKey, false))
            EditorApplication.delayCall += OpenSceneOnStartup;
    }

    private static void OpenSceneOnStartup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += OpenSceneOnStartup;
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) return;

        SessionState.SetBool(OpenedKey, true);
        var active = EditorSceneManager.GetActiveScene();
        if (!active.IsValid() || active.isDirty || EditorSceneManager.sceneCount != 1) return;
        if (string.IsNullOrEmpty(active.path) || active.path == "Assets/Scenes/SampleScene.unity")
            OpenAndFrameScene();
    }

    [MenuItem("Jungle Run 2D/Open Game Scene")]
    public static void OpenGame()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        OpenAndFrameScene();
    }

    private static void OpenAndFrameScene()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null) return;
        sceneView.in2DMode = true;
        sceneView.pivot = Vector3.zero;
        sceneView.size = 8.5f;
        sceneView.Repaint();
    }

    [MenuItem("Jungle Run 2D/Apply Landscape Settings")]
    public static void ApplyLandscape()
    {
        PlayerSettings.productName = "Jungle Run 2D";
        PlayerSettings.companyName = "Jungle Run 2D";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.junglerun2d.runner");
        AssetDatabase.SaveAssets();
    }
}
