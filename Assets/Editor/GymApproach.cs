using UnityEngine;
using UnityEditor;
using static CampusViews;

public static partial class CampusBuild {
    sealed partial class SportsYard {
        void MoveGymRoad(){
            // These four surfaces are not touched by the stadium cut-outs.
            // Always start with fresh copies so re-running the survey is idempotent.
            foreach(int i in new[]{102,120,122,297}){
                work.Change(i,(slot,p,color)=>true,p=>{
                    p.z-=GymSouthRoad.Offset(p.x,p.z);
                    return p;
                });
            }
            // Use the freshly cut variants for the shared surfaces. Keep the
            // existing stadium ring road, crossing marks, drains and campus gates.
            foreach(int i in new[]{103,104,105,109,113,290}){
                var filter=work.Node(i);
                var mesh=filter.sharedMesh;
                if(mesh.name!=work.Id(i))throw new System.InvalidOperationException("Expected cut surface "+i);
                var v=mesh.vertices;
                var origin=filter.transform.position;
                for(int k=0;k<v.Length;k++){
                    var p=(v[k]+origin)/Scale;
                    v[k].z+=Scale*GymSouthRoad.Offset(727+p.x,561-p.z);
                }
                mesh.vertices=v;
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
            Debug.Log($"CAMPUS_GYM_ROAD north={GymSouthRoad.North*Scale:F2}m wallSouth={(WhiteZ-804.5f)*Scale:F2}m clearLawn={(WhiteZ-GymSouthRoad.WalkEnd-.182f)*Scale:F2}m");
        }
        void GymRoadGrades(){
            const float center=798-GymSouthRoad.North;
            // Keep the old wall footprint walkable, including its two corners.
            work.Rect(466.13f,GymSouthRoad.WalkEnd,559.67f,WhiteZ,-9);
            work.Rect(464.3f,center-3.5f,562,center+3.5f,0);
            work.Rect(464.3f,center-5.33f,562,center-3.5f,30);
            work.Rect(464.3f,center+3.5f,562,GymSouthRoad.WalkEnd,30);
            work.Rect(464.31f,center+5.33f,466.13f,804,30);
            work.Rect(559.67f,center+5.33f,561.99f,804,30);
            work.Rect(544.5f,790.62f,559.67f,center-5.33f,-9);
        }
    }
}
