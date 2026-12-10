using UnityEngine;

public sealed class PumpjackDrive : MonoBehaviour
{
    internal Transform beam,crank,rod;
    internal readonly Transform[] pins=new Transform[2], eyes=new Transform[2], links=new Transform[2], cables=new Transform[2];
    OilDerrick owner;
    float phase=.4f;
    void Start() {
        owner=GetComponentInParent<OilDerrick>();
        if(!owner)enabled=false;
    }
    void Update() {
        if(!owner || owner.Building || owner.BeingMoved) return;
        phase=Mathf.Repeat(phase+Time.deltaTime*1.6f,2*Mathf.PI);
        Pose(phase);
    }
    internal void Pose(float angle) {
        crank.localRotation=Quaternion.Euler(angle*Mathf.Rad2Deg,0,0);
        // Intersect the walking-beam and pitman circles so both bearings stay joined.
        Vector3 pin=transform.InverseTransformPoint(pins[0].position);
        Vector3 pivot=beam.localPosition;
        Vector2 delta=new Vector2(pin.z-pivot.z,pin.y-pivot.y);
        float distance=delta.magnitude, radius=1.65f, pitman=1.73f;
        float along=(radius*radius-pitman*pitman+distance*distance)/(2*distance);
        Vector2 axis=delta/distance;
        Vector2 tail=axis*along+new Vector2(axis.y,-axis.x)*Mathf.Sqrt(Mathf.Max(0,radius*radius-along*along));
        beam.localRotation=Quaternion.Euler(Mathf.Atan2(tail.y,-tail.x)*Mathf.Rad2Deg,0,0);
        var nose=transform.InverseTransformPoint(beam.TransformPoint(new Vector3(0,-.28f,2.38f)));
        rod.localPosition=new Vector3(0,nose.y-.91f,2.34f);
        for(int i=0;i<2;i++){
            Stretch(links[i],transform.InverseTransformPoint(pins[i].position),transform.InverseTransformPoint(eyes[i].position),.115f);
            float x=i==0?-.16f:.16f;
            Stretch(cables[i],nose+Vector3.right*x,rod.localPosition+Vector3.right*x,.032f);
        }
    }
    static void Stretch(Transform part,Vector3 a,Vector3 b,float width){
        Vector3 line=b-a;
        part.localPosition=(a+b)*.5f;
        part.localRotation=Quaternion.FromToRotation(Vector3.up,line.normalized);
        part.localScale=new Vector3(width,line.magnitude,width);
    }
}
