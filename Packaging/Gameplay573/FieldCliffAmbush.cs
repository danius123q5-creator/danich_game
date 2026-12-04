using System.Collections.Generic;
using UnityEngine;

public static class FieldCliffAmbush
{
    static DeathTrain owner;
    static int furthest;
    static readonly List<TrainRocketeer> sentries=new List<TrainRocketeer>(2);
    public static bool IsSentry(TrainRocketeer enemy){return sentries.Contains(enemy);}
    public static float Range(float normal,TrainRocketeer enemy){return IsSentry(enemy)?190f:normal;}
    public static void Tick(DeathTrain train)
    {
        if(!train.Consist || !GameRoot.IsPlaying || train.Ending || train.Won || Time.timeScale<=0)return;
        int km=Mathf.FloorToInt(train.Consist.position.z/1000f);
        if(owner!=train){owner=train;furthest=km;sentries.Clear();return;}
        for(int i=sentries.Count-1;i>=0;i--){
            var enemy=sentries[i];
            if(enemy && Mathf.Abs(enemy.transform.position.z-train.Consist.position.z)<240f)continue;
            if(enemy)Object.Destroy(enemy.gameObject);
            sentries.RemoveAt(i);
        }
        if(km<=furthest)return;
        furthest=km;
        int region=TrainCanyon.RegionAt(km*1000);
        if(sentries.Count!=0 || (region!=1 && region!=3 && region!=6 && region!=7) || Random.value>=.10f)return;
        Spawn(train,Random.value<.5f?-1:1);
    }
    internal static TrainRocketeer Spawn(DeathTrain train,int side)
    {
        if(train.Wagons.Count==0)return null;
        TrainRocketeer first=null;
        for(int j=0;j<2;j++){
            float z=train.Consist.position.z+24f+j*13f;
            for(int offset=46;offset<=140;offset+=4){
                var above=new Vector3(train.CenterOfTrackAt(z)+side*offset,180,z);
                RaycastHit hit;
                if(!Physics.Raycast(above,Vector3.down,out hit,180,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    || hit.point.y<3 || hit.normal.y<.35f)continue;
                var target=train.Wagons[0].position+Vector3.up*1.8f;
                RaycastHit obstruction;
                if(Physics.Linecast(hit.point+Vector3.up*2,target,out obstruction,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    && !obstruction.transform.IsChildOf(train.Consist))continue;
                var enemy=train.SpawnRocketeer(Mathf.Max(1,train.WavesSpawned),2*j+(side>0?1:0));
                enemy.transform.position=hit.point+Vector3.up*.12f;
                enemy.gameObject.name="Cliff partisan";
                enemy.nextShot=Time.time+.15f+j*.45f;
                sentries.Add(enemy);
                if(!first)first=enemy;
                break;
            }
        }
        return first;
    }
}
