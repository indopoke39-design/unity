using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

[InitializeOnLoad]
public static class IronDuelSetup
{
    static IronDuelSetup(){EditorApplication.delayCall+=EnsureScene;}
    static void EnsureScene(){
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        EnsureSurface();
        const string scenePath="Assets/Arena.unity";
        if(!File.Exists(scenePath)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            if(!EditorSceneManager.SaveScene(scene,scenePath)) throw new System.Exception("Cannot save arena scene");
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
        PlayerSettings.productName="Iron Duel";
        PlayerSettings.companyName="Iron Duel Studio";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.ironduel.arena");
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        AssetDatabase.SaveAssets();
    }
    static void EnsureSurface(){
        const string path="Assets/Resources/IronDuelSurface.mat";
        if(File.Exists(path))return;
        if(!AssetDatabase.IsValidFolder("Assets/Resources"))AssetDatabase.CreateFolder("Assets","Resources");
        var shader=Shader.Find("Standard");
        if(shader)AssetDatabase.CreateAsset(new Material(shader),path);
    }
    [MenuItem("Iron Duel/Build Android APK")]
    public static void BuildAndroid(){
        BuildTo("Builds/IronDuel.apk");
    }
    public static void BuildCloud(){
        BuildTo("build/Android/IronDuel.apk");
    }
    static void BuildTo(string output){
        EnsureScene();
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
            throw new System.Exception("Android Build Support is required.");
        EditorUserBuildSettings.buildAppBundle=false;
        PlayerSettings.Android.useCustomKeystore=false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel23;
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Arena.unity"},output,BuildTarget.Android,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)
            throw new System.Exception("Android build failed: "+report.summary.result);
        Debug.Log("Android APK created: "+output);
    }
}
