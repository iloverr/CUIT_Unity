using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static CampusViews;

public static partial class CampusBuild {

    static IEnumerable<(string name,Vector2[] path)> CampusRoutes(){
        foreach(string line in File.ReadLines(dataFolder+"RoadWalk.txt")){
            var parts=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            if(parts.Length<5||parts.Length%2!=1)throw new InvalidDataException(line);
            float Num(int k)=>float.Parse(parts[k],System.Globalization.CultureInfo.InvariantCulture);
            var path=new Vector2[parts.Length/2];
            for(int k=0;k<path.Length;k++)path[k]=new(Num(k*2+1),Num(k*2+2));
            yield return (parts[0],path);
        }
    }
    // Walk without respawning or snapping to intermediate waypoints. Check the
    // live controller in both directions, including short diagonal approaches.
    static int AuditRoads(CampusWalk floor){
        int attempts=0,checks=0,failed=0;
        double length=0;
        float worst=0;
        foreach(var (name,path) in CampusRoutes()){
            for(int side=0;side<2;side++){
                attempts++;
                if(side==1)Array.Reverse(path);
                var start=path[0];
                if(!floor.Land(start.x,start.y,out var eye))throw new Exception("Can't land at "+name);
                bool ok=true;
                for(int i=0;i<path.Length&&ok;i++){
                    var a=path[Max(i-1,0)];var b=path[i];
                    float dist=(a-b).magnitude*Scale;
                    int n=Max(1,CeilToInt(dist/.48f));
                    length+=dist;
                    for(int j=1;j<=n;j++){
                        Vector2 p=Vector2.Lerp(a,b,(float)j/n);
                        var target=At(p.x,p.y);
                        if(i!=0)eye=floor.Advance(eye,target-eye);
                        float error=Vector2.Distance(new(eye.x,eye.z),new(target.x,target.z));
                        checks++;
                        worst=Max(worst,error);
                        if(error<=.036f)continue;
                        Debug.Log($"CAMPUS_WALK_BLOCKED {name}/{side} near {p.x:F3},{p.y:F3} drift {error:F4}");
                        ok=false;failed++;break;
                    }
                }
            }
        }
        if(failed!=0||attempts==0)throw new Exception($"Road walk: {failed} failed of {attempts}");
        Debug.Log($"CAMPUS_WALK_OK routes={attempts/2} passes={attempts} checks={checks} total={length:F1}m max_error={worst:F5}m");
        return attempts;
    }
    public static void RoadAudit(){
        EditorSceneManager.OpenScene(main);
        var fly=Camera.main.GetComponent<CampusFly>();
        AuditRoads(new CampusWalk(fly.elevations,fly.landscaping,fly.removedShrubCells));
    }
}
