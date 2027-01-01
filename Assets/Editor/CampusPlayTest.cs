using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;

// For unattended validation. Only the explicit batch entry point arms this session.
// No test objects or changes to transforms are saved to Campus.unity.
public static partial class CampusBuild {
    const string PlayKey="Campus.Runtime.QA";
    static int frames,playStage,errors;
    static double started;
    static float gateStart;
    static RenderTexture gameTest;
    static Vector3 startPosition;
    static Quaternion startRotation;
    [InitializeOnLoadMethod]
    static void ResumeVerifier(){
        if(SessionState.GetBool(PlayKey,false))RunVerifier();
    }
    public static void PlayTest(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch mode only");
        EditorSceneManager.OpenScene(main);
        SessionState.SetBool(PlayKey,true);
        RunVerifier();
        EditorApplication.isPlaying=true;
    }
    static void RunVerifier(){
        frames=playStage=errors=0;
        started=EditorApplication.timeSinceStartup;
        EditorApplication.update-=StepVerifier;EditorApplication.update+=StepVerifier;
        Application.logMessageReceived-=TrackErrors;Application.logMessageReceived+=TrackErrors;
    }
    static void TrackErrors(string text,string trace,LogType type){
        if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors++;
    }
    static void EndVerifier(int status) {
        EditorApplication.update-=StepVerifier;Application.logMessageReceived-=TrackErrors;
        SessionState.EraseBool(PlayKey);
        if(gameTest){
            if(Camera.main)Camera.main.targetTexture=null;
            gameTest.Release();UnityEngine.Object.DestroyImmediate(gameTest);
        }
        if(status==0)Debug.Log($"CAMPUS_PLAY_OK frames={frames} errors={errors}");
        EditorApplication.Exit(status);
    }
    static void StepVerifier(){
        try{
            if(EditorApplication.timeSinceStartup-started>130)throw new TimeoutException("Play phase "+playStage);
            if(!EditorApplication.isPlaying || !Application.isPlaying)return;
            var cam=Camera.main;
            if(!cam)return;
            var nav=cam.GetComponent<CampusFly>();
            if(nav.landmarks==null||Time.frameCount<4)return;
            void Assert(bool valid,string message){if(!valid)throw new Exception("Campus play "+message);}
            Assert(errors==0,"logged errors "+errors);
            if(frames>Time.frameCount)return;
            frames=Time.frameCount+2;
            switch(playStage++){
              case 0:
                Assert(nav.looking&&!nav.walking&&nav.landmarks.Length==125,"mouse / menu at entry");
                startPosition=cam.transform.position;startRotation=cam.transform.rotation;
                nav.Look(12,4);
                Assert(Quaternion.Angle(startRotation,cam.transform.rotation)>9,"free look");
                nav.SetLooking(false);
                Assert(!nav.looking&&Cursor.lockState==CursorLockMode.None,"cursor release");
                gameTest=new RenderTexture(1280,720,24){antiAliasing=2};
                cam.targetTexture=gameTest;
                Debug.Log("CAMPUS_PLAY_START entry & pointer OK");
                break;
              case 1:
                Assert(!nav.looking,"menu lost on next frame");
                nav.SetLooking(true);
                nav.Visit(30,true);
                Assert(nav.walking&&cam.fieldOfView==68&&nav.looking,"walk to entry");
                nav.ToggleFlight();Assert(!nav.walking,"walk / fly");
                nav.ToggleFlight();Assert(nav.walking,"fly / walk");
                nav.Inspect(6);
                break;
              case 2:
                Assert((cam.transform.position-CampusViews.Points[6].eye).magnitude<.01f&&!nav.walking,"shorthand view");
                cam.Render();
                var water=UnityEngine.Object.FindAnyObjectByType<CampusWater>();
                Assert(water&&water.renderCount>0&&water.lastStrength>.5f,"water mirror");
                CaptureGame(cam,"play-library");
                nav.Visit(70,false);
                break;
              case 3:
                Assert(!nav.walking && cam.nearClipPlane>=.059f,"close-up view");
                nav.Visit(22,true);
                nav.SetLooking(false);
                break;
              case 4:
                Assert(nav.walking&& !nav.looking,"menu during walk");
                nav.SwitchMode();
                Assert(nav.looking&&!nav.walking,"panel switch from walk");
                nav.SetLooking(false);nav.SwitchMode();
                Assert(nav.looking&&nav.walking,"panel switch from flight");
                nav.Inspect(4);
                CaptureGame(cam,"play-dorm");
                break;
              case 5:
                nav.Inspect(12);CaptureGame(cam,"play-porch");
                var panels=UnityEngine.Object.FindObjectsByType<CampusPlanarFinish>();
                Assert(panels.Length==2&&panels.All(x=>x.renderCount>0&&x.strength>.62f),"entrance glass and floor");
                int frontDraws=panels.Sum(x=>x.renderCount);
                nav.ToggleEvening();CaptureGame(cam,"play-porch-dusk");
                Assert(panels.Sum(x=>x.renderCount)>=frontDraws+2,"entrance probes on lighting change");
                nav.ToggleEvening();
                nav.Inspect(10);CaptureGame(cam,"play-service");
                nav.ToggleFlight();
                Assert(nav.walking && Mathf.Abs(cam.transform.position.y-CampusWalk.Eye)<.24f,"service paving");
                break;
              case 6:
                nav.Inspect(11);CaptureGame(cam,"play-letters");
                nav.Inspect(18);CaptureGame(cam,"play-entrance");
                Assert(nav.flightCollision,"aerial collision field loaded");
                // Fly into the round corner of Training Block A at low altitude.
                cam.transform.position=new Vector3((676.5f-727f)*CampusViews.Scale,5f,(561f-445f)*CampusViews.Scale);
                var flyDir=Vector3.forward*(-1f);
                for(int k=0;k<80;k++){
                    cam.transform.rotation=Quaternion.LookRotation(flyDir);
                    cam.transform.position=nav.FlyMove(flyDir*1.1f);
                }
                float stopZ=561f-cam.transform.position.z/CampusViews.Scale;
                Assert(stopZ>456f && stopZ<463.5f,"aerial wall stops the flight");
                Assert(nav.FlightClearance(cam.transform.position)<=.001f,"aerial camera not embedded");
                Debug.Log($"CAMPUS_PLAY_AERIAL_OK z={stopZ:F2}");
                break;
              case 7:
                nav.Inspect(20);CaptureGame(cam,"play-wenhui");
                nav.ToggleFlight();
                Assert(nav.walking,"riverside");
                break;
              case 8:
                var surfaces=UnityEngine.Object.FindObjectsByType<CampusPlanarFinish>();
                int before=surfaces.Sum(t=>t.renderCount);
                nav.Inspect(21);CaptureGame(cam,"play-plaza");
                nav.Inspect(15);CaptureGame(cam,"play-training");
                Assert(surfaces.Sum(t=>t.renderCount)==before,"no foyer reflection draw from across campus");
                Debug.Log("CAMPUS_GLASS_OK close, dusk relight, distance cull");
                var fixture=cam.GetComponent<CampusEvening>();
                Assert(fixture&&!fixture.active&&fixture.lampField&&fixture.luminaires,"daytime default");
                nav.ToggleEvening();
                Assert(fixture.active&&!fixture.luminaires.forceRenderingOff&&Shader.GetGlobalFloat("_CampusEvening")==1,"evening toggle");
                Assert(fixture.wenboGallery&&fixture.wenboGallery.childCount==4&&Shader.GetGlobalVector("_WenboArc").z>0,"gallery evening lights");
                Assert(!fixture.warmWindows&&Shader.GetGlobalFloat(CampusEvening.WindowToneId)==0,"default white windows");
                fixture.ToggleWindowTone();
                Assert(fixture.warmWindows&&Shader.GetGlobalFloat(CampusEvening.WindowToneId)==1,"warm windows");
                fixture.ToggleWindowTone();
                Assert(!fixture.warmWindows&&Shader.GetGlobalFloat(CampusEvening.WindowToneId)==0,"return to white windows");
                nav.Inspect(10);CaptureGame(cam,"play-dusk");
                nav.Inspect(11);CaptureGame(cam,"play-night-letters");
                nav.Inspect(6);CaptureGame(cam,"play-dusk-reflection");
                var mirror=UnityEngine.Object.FindAnyObjectByType<CampusWater>();
                int prev=mirror.renderCount;
                nav.ToggleEvening();
                CaptureGame(cam,"play-day-reflection");
                Assert(Shader.GetGlobalVector("_WenboArc")==Vector4.zero,"daytime gallery lighting off");
                Assert(mirror.renderCount>prev&&!fixture.active&&fixture.luminaires.forceRenderingOff,"daylight mirror refresh");
                Debug.Log("CAMPUS_PLAY_DETAILS sign, service, east entries, river, plaza, lighting and reflection refresh OK");
                break;
              case 9:
                var cover=UnityEngine.Object.FindAnyObjectByType<CampusSward>();
                nav.Inspect(2);cam.Render();
                Assert(cover&&cover.lastCount>100,"missing close lawn");
                int lawn=cover.lastCount;
                nav.Inspect(16);cam.Render();
                Assert(cover.lastCount==0,"aerial grass cull");
                Debug.Log($"CAMPUS_TURF_OK near={lawn} distant={cover.lastCount}");
                nav.Home();
                Assert((startPosition-cam.transform.position).magnitude<.02f&&Quaternion.Angle(startRotation,cam.transform.rotation)<.15f,"home");
                break;
              case 10:
                Assert(nav.looking&&!nav.walking,"end state");
                nav.Inspect(CampusViews.FirstUpdate);
                nav.Look(0,0);
                var plan=CampusViews.Points[CampusViews.FirstUpdate];
                Assert(plan.id=="fieldNorth"&&Quaternion.Angle(plan.rotation,cam.transform.rotation)<.1f,"sports plan orientation");
                nav.Look(.021f,.014f);
                Assert(Quaternion.Angle(plan.rotation,cam.transform.rotation)<.22f,"no yaw reversal from plan");
                nav.Visit(14,true);
                Assert(nav.walking,"court approach");
                gateStart=Time.time;
                break;
              case 11:
                if(Time.time-gateStart<.56f){playStage--;break;}
                var gates=UnityEngine.Object.FindObjectsByType<CampusCourtGate>();
                Assert(gates.Length==2&&gates.Count(t=>t.fraction>.998f)==1&&
                       gates.Count(t=>t.fraction<.001f)==1,"walking near one of two gates");
                CaptureGame(cam,"play-court-open");
                nav.ToggleFlight();
                cam.transform.position=CampusViews.At(337.3f,635.92f,1.99f);
                nav.ToggleFlight();
                Assert(nav.walking,"second court approach");
                gateStart=Time.time;
                break;
              case 12:
                if(Time.time-gateStart<.92f){playStage--;break;}
                var second=UnityEngine.Object.FindObjectsByType<CampusCourtGate>();
                Assert(second.Length==2 && second.All(t=>t.transform.parent.position.x<CampusViews.At(400,640).x ?
                        t.fraction>.998f : t.fraction==0),"other gate opens independently");
                CaptureGame(cam,"play-court-other");
                nav.Home();gateStart=Time.time;
                break;
              case 13:
                if(Time.time-gateStart<.92f){playStage--;break;}
                Assert(UnityEngine.Object.FindObjectsByType<CampusCourtGate>().All(t=>t.fraction==0),"return of both leaves");
                Debug.Log("CAMPUS_PLAY_COURT_OK 2 opened independently on foot, both closed again");
                Assert(CampusViews.MenuOrder.Distinct().Count()==CampusViews.Points.Length && 
                       CampusViews.Points[CampusViews.MenuOrder[0]].id=="laneEast","photo menu order");
                nav.Inspect(CampusViews.MenuOrder[0]);nav.ToggleFlight();
                Assert(nav.walking && Mathf.Abs(cam.transform.position.y-CampusWalk.Eye-.1f)<.005f,"south walk grade");
                CaptureGame(cam,"play-lane");
                nav.ToggleEvening();
                break;
              case 14:
                CaptureGame(cam,"play-lane-dusk");
                nav.ToggleEvening();
                nav.Inspect(Array.FindIndex(CampusViews.Points,p=>p.id=="rearDoor"));
                nav.ToggleFlight();Assert(nav.walking,"rear steps approach");
                CaptureGame(cam,"play-rear");
                nav.Home();
                Debug.Log("CAMPUS_PLAY_NAV camera, menu, flight, walking, mirror, south walk, rear entrance, return OK");
                EndVerifier(0);break;
            }
        }catch(Exception e){Debug.LogException(e);EndVerifier(9);}
    }
    static void CaptureGame(Camera cam,string name){
        cam.Render();
        var old=RenderTexture.active;RenderTexture.active=gameTest;
        var grab=new Texture2D(gameTest.width,gameTest.height,TextureFormat.RGB24,false);
        try{
            grab.ReadPixels(new Rect(0,0,gameTest.width,gameTest.height),0,0,false);grab.Apply();
            File.WriteAllBytes("Logs/"+name+".jpg",grab.EncodeToJPG(94));
        }finally{RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(grab);}
    }
}
