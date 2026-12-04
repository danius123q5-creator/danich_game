using System.Collections.Generic;
using UnityEngine;

public static class FieldSpriteClusters
{
    struct SpritePose
    {
        public Buildable building;
        public int type;
        public Vector3 position;
        public Quaternion rotation;
    }

    static readonly List<SpritePose> previousMiddle=new List<SpritePose>();
    static readonly List<SpritePose> previousDistant=new List<SpritePose>();
    static Vector3 previousRight;
    static bool ready;

    static bool RefreshPoses(List<Buildable> buildings,List<SpritePose> poses)
    {
        bool changed=buildings.Count!=poses.Count;
        for(int i=0;i<buildings.Count;i++) {
            var building=buildings[i];
            var transform=building.transform;
            var pose=new SpritePose {building=building,type=building.Type,position=transform.position,rotation=transform.rotation};
            if(i>=poses.Count) { poses.Add(pose); continue; }
            var old=poses[i];
            if(old.building==building && old.type==pose.type && old.position.Equals(pose.position) && old.rotation.Equals(pose.rotation)) continue;
            poses[i]=pose;
            changed=true;
        }
        if(poses.Count>buildings.Count) poses.RemoveRange(buildings.Count,poses.Count-buildings.Count);
        return changed;
    }

    public static void Update(Camera camera,List<Buildable> middle,List<Buildable> distant)
    {
        var right=camera ? camera.transform.right : Vector3.right;
        bool changed=RefreshPoses(middle,previousMiddle);
        changed|=RefreshPoses(distant,previousDistant);
        if(ready && !changed && right.Equals(previousRight)) return;
        LodSpriteClusters.Update(camera,middle,distant);
        // A depleted capture budget means other building types may still need a sprite.
        ready=Impostors.Budget>0;
        previousRight=right;
    }

    public static void Invalidate()
    {
        ready=false;
        previousMiddle.Clear();
        previousDistant.Clear();
    }
}
