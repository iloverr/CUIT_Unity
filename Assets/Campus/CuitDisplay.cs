#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public sealed class CuitDisplay : MonoBehaviour {
    public static CuitDisplay Current {get;private set;}
    readonly List<Vector2Int> sizes=new List<Vector2Int>();
    public IReadOnlyList<Vector2Int> Sizes=>sizes;
    public int Resolution {get;private set;}
    public int Quality {get;private set;}=0;
    public static readonly string[] Presets={"极高","高","中","低"};
    static readonly int[] Samples={8,4,2,0};
    public string AntiAliasing=>Samples[Quality]==0?"关闭 MSAA":Samples[Quality]+"× MSAA";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Setup(){
        if(Application.isBatchMode)return;
        var obj=new GameObject("Campus display");
        DontDestroyOnLoad(obj);
        Current=obj.AddComponent<CuitDisplay>();
        Current.Init();
    }
    int settle;
    void Init(){
        var d=Screen.mainWindowDisplayInfo;
        var native=d.width>0&&d.height>0?new Vector2Int(d.width,d.height):new Vector2Int(1920,1080);
        sizes.Add(native);
        foreach(int w in new[]{2560,1920,1600,1280}){
            var size=new Vector2Int(w,w*9/16);
            if(w<=native.x&&size.y<=native.y&&size!=native)sizes.Add(size);
        }
        SetQuality(0);
        SetResolution(0);
    }
    public void SetResolution(int index){
        Resolution=index;
        settle=16;
        ApplySize();
    }
    void ApplySize(){
        var size=sizes[Resolution];
        Screen.SetResolution(size.x,size.y,FullScreenMode.FullScreenWindow);
        Debug.Log($"CUIT_DISPLAY target {size.x}x{size.y}");
    }
    public void SetQuality(int index){
        Quality=index;
        settle=16;
        int top=QualitySettings.names.Length-1;
        QualitySettings.SetQualityLevel(Mathf.Max(0,top-index),true);
        QualitySettings.antiAliasing=Samples[index];
        QualitySettings.anisotropicFiltering=index<2?AnisotropicFiltering.ForceEnable:AnisotropicFiltering.Enable;
        QualitySettings.globalTextureMipmapLimit=index==3?1:0;
    }
    void Update(){
        // Recreating the swap chain for MSAA can restore the desktop size.
        // Retry only during the transition, leaving later window resizing alone.
        if(settle>0){
            settle--;
            var size=sizes[Resolution];
            if(settle%4==0&&Screen.fullScreen&&(Screen.width!=size.x||Screen.height!=size.y))ApplySize();
        }
        if(Input.GetKeyDown(KeyCode.F10)&&sizes.Count>1){
            int hd=sizes.IndexOf(new Vector2Int(1920,1080));
            SetResolution(Resolution==0?Mathf.Max(1,hd):0);
            SetQuality(Resolution==0?0:1);
        }
    }
    IEnumerator Start(){
        bool test=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cuitScreenTest")>=0;
        if(test)Application.runInBackground=true;
        // Windows can restore the native buffer during the initial fullscreen transition.
        for(int j=0;j<4;j++)yield return null;
        SetResolution(Resolution);
        if(!test)yield break;
        yield return new WaitForSecondsRealtime(2);
        var nav=Camera.main.GetComponent<CampusFly>();
        nav.SetLooking(false);
        int count=Mathf.Max(sizes.Count,Presets.Length);
        for(int i=0;i<=count;i++){
            if(i>0){
                SetResolution(i==count?0:i%sizes.Count);
                SetQuality(i==count?0:i%Presets.Length);
            }
            for(int j=0;j<20;j++)yield return null;
            var cam=Camera.main;
            var size=sizes[Resolution];
            Debug.Log($"CUIT_ACTUAL {Screen.width}x{Screen.height} {Screen.fullScreenMode} camera {cam.pixelWidth}x{cam.pixelHeight} AA {QualitySettings.antiAliasing}");
            if(Screen.width!=size.x||Screen.height!=size.y||!Screen.fullScreen||
               cam.pixelWidth!=size.x||cam.pixelHeight!=size.y||QualitySettings.antiAliasing!=Samples[Quality]){
                Debug.LogError("CUIT_SCREEN_MISMATCH");Application.Quit(8);yield break;
            }
        }
        Debug.Log("CUIT_SCREEN_OK");
        Application.Quit(0);
    }
}
#endif
