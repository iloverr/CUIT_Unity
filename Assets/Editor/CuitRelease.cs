using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;

public static class CuitRelease {
    public static void Windows()=>Build("");
    public static void Fine()=>Build("_Fine");
    public static void FullHD()=>Build("_1080p");
    static void Build(string suffix){
        PlayerSettings.defaultScreenWidth=1920;
        PlayerSettings.defaultScreenHeight=1080;
        PlayerSettings.defaultIsNativeResolution=false;
        PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
        const string product="cuit_v0.1.1";
        var folder=System.Environment.GetEnvironmentVariable("CUIT_BUILD_DIR")??Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","Builds",product+suffix));
        Directory.CreateDirectory(folder);
        PlayerSettings.productName=product;
        PlayerSettings.bundleVersion="0.1.1";
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Scenes/Campus.unity"},
            locationPathName=Path.Combine(folder,product+".exe"),
            target=BuildTarget.StandaloneWindows64, options=BuildOptions.None
        });
        if(report.summary.result!=BuildResult.Succeeded)
            throw new System.Exception($"Build failed {report.summary.totalErrors}");
        Debug.Log($"CAMPUS_RELEASE {report.summary.outputPath} {report.summary.totalSize} bytes warnings={report.summary.totalWarnings}");
    }
}
