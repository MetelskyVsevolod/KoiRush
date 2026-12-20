using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System.IO;
public static class BuildRelay
{
    [MenuItem("KoiRush/Build desktop player")]
    public static void Build()
    {
        const string path = "Assets/Relay.unity";
        if (!File.Exists(path))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
        }
        var target = EditorUserBuildSettings.activeBuildTarget;
        string ext = target == BuildTarget.StandaloneWindows64 ? ".exe"
                     : target == BuildTarget.StandaloneLinux64 ? ".x86_64"
                     : target == BuildTarget.StandaloneOSX     ? ".app"
                                                               : null;
        if (ext == null)
            throw new System.Exception("Switch to a desktop build target.");
        Directory.CreateDirectory("Build");
        var result =
            BuildPipeline.BuildPlayer(new[] { path }, "Build/KoiRush" + ext, target, BuildOptions.None);
        if (result.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Desktop build failed.");
    }
}
