using UnityEngine;

// Standing trees use their map colliders. Only a severed tree becomes a dynamic body.
public sealed class FieldTree : MonoBehaviour
{
    public MeshFilter stem;
    float height,radius,notch;
    bool falling;
    public static void Attach(GameObject root){
        var meshes=root.GetComponentsInChildren<MeshFilter>();
        MeshFilter support=null;float lowest=float.PositiveInfinity;
        foreach(var m in meshes){
            if(!FieldGeometry.Surface(m))continue;
            float bottom=m.GetComponent<Renderer>().bounds.min.y;
            if(bottom<lowest){lowest=bottom;support=m;}
        }
        if(!support)return;
        var tree=root.AddComponent<FieldTree>();tree.stem=support;
        tree.height=.1f;
        foreach(var m in meshes)tree.height=Mathf.Max(tree.height,m.GetComponent<Renderer>().bounds.max.y-root.transform.position.y);
        tree.radius=Mathf.Clamp(tree.height*.029f,.10f,.48f);
    }
    public bool Damage(MeshFilter mesh,Vector3 point,float reach){
        if(falling)return true;
        if(mesh!=stem)return false;
        var basePoint=transform.position;
        var offset=point-basePoint;
        float lateral=new Vector2(offset.x,offset.z).magnitude;
        if(reach>=Vector3.Distance(point,basePoint+Vector3.up*height*.5f)+height*.59f){
            RemoveTree();return true;
        }
        if(lateral>radius+reach || offset.y-reach>height*.7f || offset.y+reach<0)return false;
        notch+=Mathf.Max(.04f,reach-Mathf.Max(0,lateral-radius));
        if(notch>=radius*1.8f)Fall(point);
        else BuildingVoxelDebris.Burst(point,.15f,new Color(.35f,.23f,.12f),2);
        return true;
    }
    public void RemoveTree(){
        FieldMapCulling.Damaged(transform);
        gameObject.SetActive(false);Destroy(gameObject);
    }
    public void Fall(Vector3 hit){
        if(falling)return;falling=true;
        FieldMapCulling.Damaged(transform);
        foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;
        var capsule=gameObject.AddComponent<CapsuleCollider>();
        float sy=Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.y));
        capsule.height=height/sy;capsule.radius=radius/Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.x));capsule.center=Vector3.up*capsule.height*.5f;
        var rb=gameObject.AddComponent<Rigidbody>();rb.mass=Mathf.Max(12,height*7);rb.interpolation=RigidbodyInterpolation.Interpolate;
        var direction=Vector3.ProjectOnPlane(transform.position-hit,Vector3.up);
        if(direction.sqrMagnitude<.001f)direction=transform.right;
        rb.angularVelocity=Vector3.Cross(Vector3.up,direction.normalized)*1.1f;
        rb.AddForce(direction.normalized*.8f,ForceMode.VelocityChange);
        Destroy(gameObject,18f);
    }
}
