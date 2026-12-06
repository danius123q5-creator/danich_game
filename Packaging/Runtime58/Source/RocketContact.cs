using System.Collections.Generic;
using UnityEngine;

public static class RocketContact
{
    private static readonly List<Zombie> candidates = new List<Zombie>();
    public static Zombie First(Vector3 from, Vector3 to, out Vector3 point)
    {
        point=to;
        Vector3 step=to-from;
        float nearest=step.magnitude;
        if(nearest<.00001f) return null;
        Ray path=new Ray(from,step/nearest);
        ZombieGrid.Near((from+to)*.5f,nearest*.5f+4f,candidates);
        Zombie first=null;
        foreach(var zombie in candidates)
        {
            if(!zombie || zombie.Defeated) continue;
            CharacterController body=zombie.HitBody;
            if(!body || !body.enabled) continue;
            Bounds bounds=body.bounds;
            float radius=Mathf.Min(bounds.extents.x,bounds.extents.z);
            Vector3 axis=bounds.center;
            float half=Mathf.Max(0,bounds.extents.y-radius);
            axis.y=Mathf.Clamp(from.y,axis.y-half,axis.y+half);
            if((axis-from).sqrMagnitude<=radius*radius) {point=from;return zombie;}
            if(body.Raycast(path,out RaycastHit hit,nearest))
            {
                nearest=hit.distance; point=hit.point; first=zombie;
            }
        }
        return first;
    }
}
