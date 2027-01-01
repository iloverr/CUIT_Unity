#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using UnityEngine;
using System.Collections;
public sealed class CuitDisplay : MonoBehaviour {
    bool exact;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Setup(){
        if(Application.isBatchMode)return;
        var obj=new GameObject("Campus display");
        DontDestroyOnLoad(obj);
        obj.AddComponent<CuitDisplay>().Apply();
    }
    void Apply(){
        var d=Screen.mainWindowDisplayInfo;
        int w=exact?1920:(d.width>0?d.width:1920);
        int h=exact?1080:(d.height>0?d.height:1080);
        Screen.SetResolution(w,h,FullScreenMode.FullScreenWindow);
        QualitySettings.antiAliasing=exact?4:8;
        QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
        QualitySettings.globalTextureMipmapLimit=0;
        Debug.Log($"CUIT_DISPLAY desktop {d.width}x{d.height}, target {w}x{h}");
    }
    void Update(){
        if(Input.GetKeyDown(KeyCode.F10)){exact=!exact;Apply();}
    }
    IEnumerator Start(){
        bool test=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cuitScreenTest")>=0;
        if(test)Application.runInBackground=true;
        // Windows may restore the native desktop buffer during the first fullscreen transition.
        for(int j=0;j<4;j++)yield return null;
        Apply();
        for(int i=0;i<(test?3:1);i++){
            for(int j=0;j<18;j++)yield return null;
            var cam=Camera.main;
            Debug.Log($"CUIT_ACTUAL {Screen.width}x{Screen.height} {Screen.fullScreenMode} camera {cam.pixelWidth}x{cam.pixelHeight} AA {QualitySettings.antiAliasing}");
            if(!test)yield break;
            if(i<2){exact=!exact;Apply();}
        }
        Application.Quit();
    }
}
#endif