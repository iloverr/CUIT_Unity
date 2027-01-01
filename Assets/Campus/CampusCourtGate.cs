using UnityEngine;

// A complete return of the ball-stop mesh is visible at rest. The inset leaf
// slides behind the fixed panel when the visitor walks up on either side.
public sealed class CampusCourtGate : MonoBehaviour {
    public CampusFly visitor;
    public float travel=3.65f;
    public float fraction { get; private set; }
    Vector3 closed;
    void Awake(){closed=transform.localPosition;}
    void LateUpdate(){
        if(!visitor)return;
        var p=transform.parent.InverseTransformPoint(visitor.transform.position);
        float d=new Vector2(p.x,p.z).magnitude;
        bool nearby=visitor.walking&&d<(fraction>0?5.79f:4.94f)&&p.y<4;
        fraction=Mathf.MoveTowards(fraction,nearby?1:0,Time.deltaTime*(nearby?2.64f:1.41f));
        transform.localPosition=closed+Vector3.right*(travel*Mathf.SmoothStep(0,1,fraction));
    }
}
