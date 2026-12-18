using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

public static class BBBuild
{
    public static void BuildPlayer()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("StartCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.08f, 0.1f, 1f);
        camGo.transform.position = new Vector3(0, 0, -5);

        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        var simType = System.Type.GetType("StandaloneInputModuleEx, AOTMain");
        if (simType != null) esGo.AddComponent(simType);
        else esGo.AddComponent<StandaloneInputModule>();
        var ddolType = System.Type.GetType("DontDestroyOnLoad, AOTMain");
        if (ddolType != null) esGo.AddComponent(ddolType);

        string scenePath = "Assets/BBBootScene.unity";
        EditorSceneManager.SaveScene(scene, scenePath);

        PlayerSettings.companyName = "BBWin";
        PlayerSettings.productName = "Monolith";
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/app_icon.png");
        if (iconTex != null)
        {
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, new[] { iconTex, iconTex, iconTex, iconTex, iconTex, iconTex, iconTex });
        }
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Standalone, ApiCompatibilityLevel.NET_4_6);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[]
        {
            GraphicsDeviceType.OpenGLES3,
            GraphicsDeviceType.Direct3D11
        });

        string buildDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "build"));
        Directory.CreateDirectory(buildDir);
        string exePath = Path.Combine(buildDir, "BBWinHost.exe");

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"[BBBuild] Result={report.summary.result}, errors={report.summary.totalErrors}, output={exePath}");
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
