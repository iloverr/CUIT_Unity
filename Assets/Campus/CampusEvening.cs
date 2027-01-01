using UnityEngine;

// Shared by the walking and aerial cameras. Daylight is the saved baseline.
// The light field and the lamp mesh are local project assets, with no runtime bake.
[DisallowMultipleComponent,RequireComponent(typeof(Camera))]
public sealed class CampusEvening : MonoBehaviour {
    public Texture2D lampField;
    public MeshRenderer luminaires;
    public Transform desk,plinth;
    public Transform wenboGallery;
    // The geometry and its nighttime irradiance use one layout in survey units.
    public const int WenboBays=60;
    public const float WenboRadius=290.4f, BayAngle=.016f, Storey=4.9f, TubeY=4.205f;
    public const float TubeHalf=.897f;
    public bool active {get; private set;}
    public bool warmWindows {get; private set;}
    public static readonly int WindowToneId=Shader.PropertyToID("_CampusWindowTone");
    public void ToggleWindowTone(){
        if(!active)return;
        warmWindows=!warmWindows;
        Show(true);
    }
    static readonly int fieldId=Shader.PropertyToID("_CampusLampField");
    static readonly int levelId=Shader.PropertyToID("_CampusEvening");
    void OnEnable(){Show(false);}
    void OnDisable(){Show(false);}
    public void Show(bool enabled){
        active=enabled&&lampField&&luminaires;
        if(luminaires)luminaires.forceRenderingOff=!active;
        Shader.SetGlobalTexture(fieldId,active?lampField:Texture2D.blackTexture);
        Shader.SetGlobalFloat(levelId,active?1:0);
        if(!active)warmWindows=false;
        Shader.SetGlobalFloat(WindowToneId,warmWindows?1:0);
        var arc=Vector4.zero;
        if(active&&wenboGallery){
            Vector3 p=wenboGallery.position;
            arc=new Vector4(p.x,p.z,1f/CampusViews.Scale,WenboRadius);
            Shader.SetGlobalVector("_WenboRow",new Vector4(BayAngle,WenboBays,TubeY,Storey));
            Shader.SetGlobalFloat("_WenboHalf",TubeHalf);
        }
        Shader.SetGlobalVector("_WenboArc",arc);
        if(active){
            if(desk)Shader.SetGlobalMatrix("_CampusDesk",desk.worldToLocalMatrix);
            if(plinth)Shader.SetGlobalMatrix("_CampusLetters",plinth.worldToLocalMatrix);
        }
        // Invalidate the otherwise reusable planar reflection when the light changes.
        var water=FindAnyObjectByType<CampusWater>();
        if(water)water.Refresh();
    }
}
