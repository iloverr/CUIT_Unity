#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using UnityEngine;
using System.Collections;
using System.IO;
public sealed class CuitPlayerCheck : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Check(){
        if(Application.isBatchMode && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cuitCheck")>=0)
            new GameObject("Release check").AddComponent<CuitPlayerCheck>();
    }
    IEnumerator Start(){
        Application.runInBackground=true;
        for(int i=0;i<12;i++)yield return null;
        var cam=Camera.main;
        var nav=cam.GetComponent<CampusFly>();
        var mood=cam.GetComponent<CampusEvening>();
        var rt=new RenderTexture(1280,720,24);
        var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
        for(int i=0;i<2;i++){
            if(i==1)nav.ToggleEvening();
            for(int j=0;j<6;j++)yield return null;
            if(!nav.enabled || mood.active!=(i==1)||!mood.wenboGallery){Application.Quit(3);yield break;}
            var prev=RenderTexture.active;
            cam.targetTexture=rt;
            cam.Render();
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1280,720),0,0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(Application.temporaryCachePath,"cuit-check-"+i+".jpg"),tex.EncodeToJPG(94));
            RenderTexture.active=prev;
            cam.targetTexture=null;
        }
        // Aerial collision smoke test: blocked at a facade, free above the roof, landing on clearance.
        const float Scale=0.8977594717861237f;
        if(!nav.flightCollision){Debug.LogError("CUIT_FLIGHT field missing");Application.Quit(4);yield break;}
        Vector3 At(float sx,float h,float sz){return new Vector3((sx-727f)*Scale,h,(561f-sz)*Scale);}
        cam.transform.position=At(676.5f,5f,445f);
        for(int k=0;k<80;k++)cam.transform.position=nav.FlyMove(new Vector3(0,0,-1.1f));
        float stopZ=561f-cam.transform.position.z/Scale;
        if(stopZ<456f||stopZ>463.5f||nav.FlightClearance(cam.transform.position)>.001f){
            Debug.LogError("CUIT_FLIGHT wall "+stopZ);Application.Quit(5);yield break;
        }
        cam.transform.position=At(676.5f,26f,445f);
        for(int k=0;k<80;k++)cam.transform.position=nav.FlyMove(new Vector3(0,0,-1.1f));
        float overZ=561f-cam.transform.position.z/Scale;
        if(overZ<468f){Debug.LogError("CUIT_FLIGHT roof "+overZ);Application.Quit(6);yield break;}
        cam.transform.position=At(791f,30f,555f);
        for(int k=0;k<120;k++)cam.transform.position=nav.FlyMove(new Vector3(0,-.5f,0));
        if(cam.transform.position.y<.2f||cam.transform.position.y>.8f){
            Debug.LogError("CUIT_FLIGHT ground "+cam.transform.position.y);Application.Quit(7);yield break;
        }
        Debug.Log($"CUIT_FLIGHT_OK stopZ={stopZ:F2} overZ={overZ:F2} landY={cam.transform.position.y:F2}");
        Debug.Log("CUIT_PLAYER_OK "+Application.productName+" "+Application.temporaryCachePath);
        Application.Quit(0);
    }
}
#endif
