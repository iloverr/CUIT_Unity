using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static CampusViews;

[RequireComponent(typeof(Camera))]
public sealed partial class CampusFly : MonoBehaviour {
    [Serializable] public sealed class Place {
        public string title;
        public float x,h,z,yaw,pitch,fov,walkX,walkZ,walkHeading,walkPitch;
    }
    [Serializable] public sealed class Guide {public Place[] locations;}
    public TextAsset destinations, elevations;
    [Tooltip("Top-surface flight field baked by FlightField.Build (aerial collision).")]
    public TextAsset flightField;
    [HideInInspector] public CampusWalk.Patch[] landscaping;
    [HideInInspector] public int[] removedShrubCells;
    [Range(.5f,5)] public float sensitivity=1.93f;
    [Range(2,30)] public float flightSpeed=11.5f;
    public bool walking {get;private set;}
    public bool looking {get;private set;}
    public bool flightCollision {get{return flight!=null&&flight.ready;}}
    // Aerial movement with collision: the same path the aerial update takes.
    public Vector3 FlyMove(Vector3 step){
        var p=flight!=null&&flight.ready?flight.Advance(transform.position,step):transform.position+step;
        p.y=Clamp(p.y,-5,1250);
        return p;
    }
    public float FlightClearance(Vector3 p){return flight!=null?flight.Penetration(p):float.NegativeInfinity;}
    public Place[] landmarks {get;private set;}
    CampusWalk terrain;
    CampusFlight flight;
    Camera eye;
    CampusEvening twilight;
    Vector3 home;
    Quaternion orientation;
    float homeFov,yaw,pitch,initialShadow;
    int selected=-1,detail=69;
    bool readout;
    string location="校园全景";
    public void Prepare(){
        if(eye)return;
        eye=GetComponent<Camera>();
        twilight=GetComponent<CampusEvening>();
        home=transform.position;orientation=transform.rotation;homeFov=eye.fieldOfView;
        initialShadow=QualitySettings.shadowDistance;
        landmarks=destinations?JsonUtility.FromJson<Guide>(destinations.text).locations:Array.Empty<Place>();
        if(elevations)terrain=new CampusWalk(elevations,landscaping,removedShrubCells);
        if(flightField)flight=new CampusFlight(flightField);
    }
    void Start(){Prepare();Home();SetLooking(true);}
    void OnEnable(){if(eye)SetLooking(true);}
    void OnDisable(){
        if(eye)QualitySettings.shadowDistance=initialShadow;
        if(twilight&&twilight.active)twilight.Show(false);
        if(Application.isPlaying)Release();
        DisposeMenu();
    }
    static void Release(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    void OnApplicationFocus(bool focused){
        if(!eye)return;
        if(focused)SetLooking(looking);else Release();
    }
    public void SetLooking(bool enabled){
        if(looking&&!enabled&&selected>=0){
            category=selected>=landmarks.Length?0:selected>=70?2:1;
            revealSelected=true;
        }
        looking=enabled;
        if(enabled){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
        else Release();
    }
    void PlaceView(Vector3 p,Quaternion rot,float fov,string title,bool onFoot=false){
        if(!onFoot&&flightCollision)p=flight.SafeStart(p);
        transform.SetPositionAndRotation(p,rot);
        // Euler conversion is ambiguous for the almost vertical plan views.
        // Recover heading from the horizontal projection and keep it on the next frame.
        var forward=rot*Vector3.forward;
        yaw=Repeat(Atan2(forward.x,forward.z)*Rad2Deg,360);
        pitch=Atan2(-forward.y,new Vector2(forward.x,forward.z).magnitude)*Rad2Deg;
        walking=onFoot;location=title;eye.fieldOfView=onFoot?68:fov;
        RefreshRange();
    }
    void RefreshRange(){
        float y=transform.position.y;
        // Keep even the corners of the near plane inside the collision box at building height.
        float tan=Tan(eye.fieldOfView*Deg2Rad*.5f);
        float safe=.23f/Sqrt(1+tan*tan*(1+eye.aspect*eye.aspect));
        eye.nearClipPlane=Min(Clamp(y*.0054f,.06f,2.8f),safe+Max(0,y-51f)*.01f);
        if(!Application.isPlaying)return;
        float dist=Clamp(210+Max(0,y-10)*1.42f,210,990);
        if(Abs(QualitySettings.shadowDistance-dist)>2)QualitySettings.shadowDistance=dist;
    }
    public void Home(){selected=-1;PlaceView(home,orientation,homeFov,"校园全景");}
    public void Inspect(int index){
        if(index<0 || index>=Points.Length)return;
        var shot=Points[index];
        selected=landmarks.Length+index;
        PlaceView(shot.eye,shot.rotation,shot.fov,shot.label);
    }
    public void Visit(int index,bool onFoot){
        if(index<0||index>=landmarks.Length)return;
        var q=landmarks[index];selected=index;
        if(index>=70)detail=index;
        if(index!=0&&onFoot&&terrain!=null&&terrain.Land(q.walkX,q.walkZ,out var landed)){
            PlaceView(landed,Quaternion.Euler(q.walkPitch,q.walkHeading,0),68,q.title,true);
        }else{
            PlaceView(At(q.x,q.z,q.h),Quaternion.Euler(q.pitch,q.yaw,0),q.fov,q.title);
        }
    }
    public void ToggleFlight(){
        var p=transform.position;
        if(walking){
            if(flightCollision)transform.position=flight.SafeStart(p);
            walking=false;eye.fieldOfView=homeFov;RefreshRange();return;
        }
        if(terrain!=null&&terrain.Land(p.x/Scale+727,561-p.z/Scale,out var landed))
            PlaceView(landed,Quaternion.Euler(Clamp(pitch,-35,30),yaw,0),68,location,true);
    }
    public void Look(float x,float y){
        if(x==0 && y==0)return;
        yaw=Repeat(yaw+x*sensitivity,360);
        pitch=Clamp(pitch-y*sensitivity,-89.99f,89.99f);
        transform.rotation=Quaternion.Euler(pitch,yaw,0);
    }
    // The on-screen command and the F shortcut must also work while the
    // landmark panel owns the pointer. Resume looking on the next frame.
    public void SwitchMode(){
        ToggleFlight();
        if(!looking)SetLooking(true);
    }
    public void ToggleEvening(){
        if(twilight)twilight.Show(!twilight.active);
    }
    void Update(){
        if(Input.GetKeyDown(KeyCode.Tab)){SetLooking(!looking);return;}
        if(Input.GetKeyDown(KeyCode.Escape)){SetLooking(false);return;}
        if(Input.GetKeyDown(KeyCode.Home)){Home();SetLooking(true);return;}
        if(Input.GetKeyDown(KeyCode.F)){SwitchMode();return;}
        if(Input.GetKeyDown(KeyCode.N)){ToggleEvening();return;}
        if(Input.GetKeyDown(KeyCode.L)&&twilight&&twilight.active){twilight.ToggleWindowTone();return;}
        for(int i=0;i<ShortcutCount;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+(i+1)%10))){Inspect(i);SetLooking(true);return;}
        if(landmarks.Length>70&&(Input.GetKeyDown(KeyCode.PageUp)||Input.GetKeyDown(KeyCode.PageDown))){
            int diff=Input.GetKeyDown(KeyCode.PageDown)?1:-1;
            int n=landmarks.Length-70;
            detail=detail<70?(diff==1?70:landmarks.Length-1):70+(n+detail-70+diff)%n;
            Visit(detail,false);SetLooking(true);return;
        }
        if(!looking)return;
        if(Input.GetKeyDown(KeyCode.H))readout=!readout;
        Look(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));
        bool fast=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        float dt=Min(.088f,Time.unscaledDeltaTime);
        var fwd=walking?Quaternion.Euler(0,yaw,0)*Vector3.forward:transform.forward;
        var move=fwd*Input.GetAxisRaw("Vertical")+transform.right*Input.GetAxisRaw("Horizontal");
        if(walking){
            if(move.sqrMagnitude>.0001f)
                transform.position=terrain.Advance(transform.position,move.normalized*((fast?5.2f:2.02f)*dt));
        }else{
            if(Input.GetKey(KeyCode.E))move.y++;
            if(Input.GetKey(KeyCode.Q))move.y--;
            float speed=fast?Max(flightSpeed*4.9f,transform.position.y*.352f):flightSpeed;
            if(Input.GetKey(KeyCode.LeftControl))speed*=.18f;
            var step=move.normalized*(speed*dt);
            transform.position=FlyMove(step);
        }
        RefreshRange();
    }
}

public sealed partial class CampusFly {
    GUIStyle text,heading,tiny;
    Font font;
    int category;
    bool revealSelected;
    Vector2 scroll;
    float startTime=-1;
    const int RowHeight=36;
    static readonly string[] sections={"实景机位","校园地标","细节巡看"};
    static readonly Color deep=new Color(.052f,.099f,.117f,.945f),jade=new Color(.568f,.888f,.773f);
    void DisposeMenu(){
        if(font)Destroy(font);
        font=null;text=null;
    }
    void Styles(){
        if(text!=null)return;
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","Noto Sans CJK SC","Arial"},20);
        GUIStyle Style(int size,FontStyle bold) {
            var s=new GUIStyle(GUI.skin.label){
                font=font,fontSize=size,fontStyle=bold,clipping=TextClipping.Clip,
                alignment=TextAnchor.MiddleLeft,wordWrap=false,richText=false,padding=new RectOffset(0,0,0,0)};
            s.normal.textColor=Color.white;
            return s;
        }
        text=Style(16,FontStyle.Normal);heading=Style(22,FontStyle.Bold);tiny=Style(14,FontStyle.Normal);
    }
    void Fill(Rect r,Color col){
        var old=GUI.color;GUI.color=col;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
    }
    void Label(Rect r,string s,GUIStyle style,Color col){
        var old=GUI.contentColor;GUI.contentColor=col;
        GUI.Label(r,s,style);GUI.contentColor=old;
    }
    bool Action(Rect r,string title,bool active=false){
        var over=r.Contains(Event.current.mousePosition);
        if(active||over)Fill(r,active?new Color(.142f,.318f,.311f):new Color(.124f,.208f,.233f));
        Label(new Rect(r.x+11,r.y,r.width-18,r.height),title,text,active?jade:Color.white);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    void DisplayOptions(CuitDisplay display){
        var sizes=display.Sizes;
        var selectedSize=sizes[display.Resolution];
        string desc=$"分辨率    {selectedSize.x} × {selectedSize.y} 全屏";
        Label(new Rect(25,100,350,28),desc,tiny,jade);
        float width=372f/sizes.Count;
        for(int i=0;i<sizes.Count;i++){
            var size=sizes[i];
            string label=i==0?"原生":$"{size.y}p";
            if(Action(new Rect(16+i*width,129,width-3,32),label,i==display.Resolution))
                display.SetResolution(i);
        }
        Label(new Rect(25,166,355,26),"画质    "+display.AntiAliasing,tiny,jade);
        for(int i=0;i<CuitDisplay.Presets.Length;i++)
            if(Action(new Rect(16+i*93,194,90,32),CuitDisplay.Presets[i],i==display.Quality))
                display.SetQuality(i);
    }
#endif
    void OnGUI(){
        if(!eye)return;
        if(startTime<0)startTime=Time.realtimeSinceStartup;
        var t=Time.realtimeSinceStartup-startTime;
        if(looking&&!readout&&t>5)return;
        Styles();
        var prior=GUI.matrix;
        float scale=Clamp(Min(Screen.width/1080f,Screen.height/840f),.67f,1.64f);
        scale=Min(scale,Screen.width/454f,Screen.height/486f);
        if(scale<=.01f)return;
        var width=Screen.width/scale;var height=Screen.height/scale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        try {
            if(looking){
                if(readout){
                    var p=transform.position;
                    var label=(walking?"步行":"航拍")+"   ·   "+location+$"      X {p.x:F1}    Y {p.y:F1}    Z {p.z:F1} m      朝向 {yaw:F1}°    俯仰 {-pitch:F1}°";
                    float w=Min(width-40,text.CalcSize(new GUIContent(label)).x+32);
                    Fill(new Rect(20,20,w,40),deep);Label(new Rect(36,20,w-22,40),label,text,Color.white);
                }
                if(readout||t<5){
                    float fade=readout?1:Clamp01(5-t);
                    const string hint="鼠标转向     WASD 移动     F 步行 / 航拍     N 白天 / 夜景     L 窗灯     Tab 地标     H 信息";
                    float w=Min(width-20,tiny.CalcSize(new GUIContent(hint)).x+34);
                    var r=new Rect((width-w)*.5f,height-59,w,36);
                    Fill(r,new Color(deep.r,deep.g,deep.b,fade*.84f));
                    Label(new Rect(r.x+17,r.y,w-24,r.height),hint,tiny,new Color(1,1,1,fade));
                }
                return;
            }
            float h=Min(height-40,746),left=22,top=(height-h)*.5f;
            GUI.BeginGroup(new Rect(left,top,404,h));
            Fill(new Rect(0,0,404,h),deep);
            Fill(new Rect(0,0,4,h),jade);
            Label(new Rect(25,13,125,42),"校园漫游",heading,Color.white);
            if(twilight&&Action(new Rect(155,16,124,34),twilight.active?"切回白天  N":"查看夜景  N",twilight.active))ToggleEvening();
            if(Action(new Rect(282,16,105,34),"返回  Tab"))SetLooking(true);
            bool night=twilight&&twilight.active;
            if(night){
                string tone=twilight.warmWindows?"暖黄":"白光";
                if(Action(new Rect(228,57,160,35),"窗灯 · "+tone+"    L",true))twilight.ToggleWindowTone();
            }
            if(Action(new Rect(16,57,night?207:372,35),walking?"切换为自由航拍    F":"切换为落地步行    F",true)){
                SwitchMode();
            }
            float extra=0;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(CuitDisplay.Current){
                DisplayOptions(CuitDisplay.Current);
                extra=134;
            }
#endif
            for(int j=0;j<3;j++) {
                var rect=new Rect(17+124*j,104+extra,121,36);
                if(Action(rect,sections[j],category==j)){category=j;scroll=Vector2.zero;revealSelected=false;}
            }
            int count=category==0?Points.Length:category==1?Min(70,landmarks.Length):Max(0,landmarks.Length-70);
            float listHeight=Max(1,h-228-extra);
            if(revealSelected){
                int row=category==0?System.Array.IndexOf(MenuOrder,selected-landmarks.Length):
                    selected-(category==2?70:0);
                if(row*RowHeight<scroll.y || (row+1)*RowHeight>scroll.y+listHeight)
                    scroll.y=Clamp((row+.5f)*RowHeight-listHeight*.5f,0,Max(0,count*RowHeight-listHeight));
                revealSelected=false;
            }
            scroll.y=Clamp(scroll.y,0,Max(0,count*RowHeight-listHeight));
            scroll=GUI.BeginScrollView(new Rect(17,149+extra,374,listHeight),scroll,new Rect(0,0,350,count*RowHeight),false,false);
            int first=Max(0,FloorToInt(scroll.y/RowHeight)),last=Min(count,CeilToInt((scroll.y+listHeight)/RowHeight)+1);
            for(int j=first;j<last;j++){
                // Show the latest photo locations at the top. Digit keys keep their original poses.
                int view=category==0?MenuOrder[j]:0;
                int code=category==0?landmarks.Length+view:category==1?j:j+70;
                string mark=category==0?(view<ShortcutCount?((view+1)%10).ToString():"·"):(j+1).ToString("00");
                string title=category==0?Points[view].label:landmarks[code].title;
                if(Action(new Rect(0,j*RowHeight,350,RowHeight-1),mark+"     "+title,selected==code)){
                    if(category==0)Inspect(view);else Visit(code,walking);
                    SetLooking(true);
                }
            }
            GUI.EndScrollView();
            Fill(new Rect(22,h-70,355,1),new Color(.25f,.354f,.352f));
            Label(new Rect(25,h-64,358,25),"Q / E 升降     Shift 加速     Ctrl 慢飞     Home 复位",tiny,Color.white);
#if UNITY_STANDALONE && !UNITY_EDITOR
            Label(new Rect(25,h-39,248,25),"1–9、0 机位    PgUp / PgDn 巡看",tiny,jade);
            if(Action(new Rect(286,h-39,102,29),"退出游戏"))Application.Quit();
#else
            Label(new Rect(25,h-39,358,25),"滚轮翻页     1–9、0 机位     PgUp / PgDn 巡看",tiny,jade);
#endif
            GUI.EndGroup();
        } finally {GUI.matrix=prior;}
    }
}
