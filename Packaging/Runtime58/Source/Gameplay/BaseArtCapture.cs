using System;
using System.Collections;
using System.Linq;
using System.IO;
using UnityEngine;

public partial class GameRoot {
    IEnumerator CaptureBaseScenes(string folder) {
        int map = int.Parse(OnlineProtocol.Argument("-art-map"));
        bool night = OnlineProtocol.Argument("-art-night") != null;
        UnityEngine.Random.InitState(8319 + map);
        if (map == 0) {
            var header = SaveSystem.ReadHeader(2);
            if (!header.exists || header.wave != 8 || !SaveSystem.ApplySlotToPrefs(2) || PlayerPrefs.GetInt("save_map") != 0)
                throw new InvalidDataException("Expected forest defense slot 3 wave 8");
            StartGame(true);
        } else {
            Sandbox = Infinite = true;
            GameBootstrap.MapVariant = map;
            GameBootstrap.ForceNight = night;
            GameBootstrap.ForceDay = !night;
            StartGame(false);
        }
        CullingSettings.Enabled = false;
        yield return new WaitForSecondsRealtime(1.3f);
        PlayerController.Me.enabled = false;
        GameManager.Instance.enabled = false;
        var cam = Camera.main;
        var weapon = cam.transform.Find("Viewmodel");
        if (weapon) weapon.gameObject.SetActive(false);
        var centre = MapLandscape.Centre(map);
        if(map==6) {
            float best=float.MinValue;
            for(int x=-180;x<=180;x+=5)for(int z=-180;z<=180;z+=5) {
                if(MapLandscape.Reserved(x,z,24))continue;
                float min=1000, max=-1000;
                for(int dx=-13;dx<=23;dx+=4)for(int dz=-6;dz<=34;dz+=4) {
                    float h=GameBootstrap.Hill(x+dx,z+dz);
                    min=Mathf.Min(min,h); max=Mathf.Max(max,h);
                }
                float shore=GameBootstrap.Hill(x+5,z-18);
                float score= Mathf.Min(min-GameBootstrap.Cur.water,1f)*12-(max-min)-Mathf.Abs(shore-GameBootstrap.Cur.water)*2;
                if(score>best){best=score;centre=new Vector2(x-26,z-22);}
            }
        }
        if(night) {
            FindFirstObjectByType<DayNight>().SetArtHour(.505f);
            yield return null;
        }
        Vector3 Site(float x, float z) {
            float px=centre.x+26+x, pz=centre.y+22+z;
            return new Vector3(px,GameBootstrap.Hill(px,pz),pz);
        }
        Buildable Place(int type,float x,float z,int level=1,float turn=0) {
            var b=CaptureBuilding(type,Site(x,z),level);
            b.transform.rotation=Quaternion.Euler(0,turn,0);
            if(b.visualLevel!=b.Level)b.RebuildVisual();
            return b;
        }
        if(map!=0) {
            Place(29,-3,3,3);
            Place(27,-3,6); Place(27,-3,9); Place(59,-3,12);
            Place(61,-3,15); Place(60,-3,18); Place(61,-3,21); Place(47,-3,24);
            Place(47,3,24); Place(47,9,24); Place(48,4,19); Place(48,11,19);
            Place(32,9,0,2); for(int z=3;z<=12;z+=3) Place(30,9,z);
            Place(31,9,15,2); Place(1,18,8,2); Place(23,21,19,3);
            for(int i=0;i<8;i++) { Place(16,-11,2+i*4.4f,2,90); if(i!=3)Place(16,-11+i*4.4f,32,2); }
            Place(0,-9,4,3); Place(0,6,30,3); Place(15,18,25,2); Place(53,16,14);
            if(map==4) Place(FieldGameplay.WindTurbineId,-23,41);
            if(map==6) {Place(18,3,-4);Place(5,5,-12);}
        }
        string[] names = map==0 ? new[]{"coop","sandbox","riverbase","woodland","hillside","tower"} :
            map==3 ? new[]{"defense","zombies","desertgrid","perimeter","horde","wall"} :
            map==6 ? new[]{"vehicle","car","bridge","airdrop"} :
            night ? new[]{"night"} : new[]{"oil","power","line","refinery","petrolpipe","tank","drilling","metalvat","oreflow","aircraft","snowwalker","windfarm","refineryworks","fortwall","sentryline","oilchain"};
        if(map==0 && Buildable.All.Count<500)throw new InvalidDataException("Incomplete forest base");
        File.WriteAllText(Path.Combine(folder,"world.txt"),"map="+map+" buildings="+Buildable.All.Count+" forestSlot="+(map==0?"3":"none"));
        int n=0;
        foreach(string name in names) {
            Transform hero;
            Vector3 offset = new Vector3(.65f,.44f,-1);
            float extra=1, shift=.16f;
            int type=0;
            Vector3 near=Site(2,8);
            switch(name) {
            case "coop": type=59; near=new Vector3(13,0,24); extra=1.5f; break;
            case "sandbox": type=59; near=new Vector3(13,0,24);extra=4;offset=new Vector3(.75f,.63f,-1);break;
            case "riverbase": type=36;near=new Vector3(26,0,28);offset=new Vector3(1,.95f,.6f);extra=2.8f;break;
            case "woodland": type=0;near=new Vector3(5,0,76);offset=new Vector3(-.6f,.37f,1);extra=1.7f;break;
            case "hillside": type=38;near=new Vector3(-58,0,75);offset=new Vector3(-1,1.35f,.2f);extra=2.15f;break;
            case "tower": type=48;near=new Vector3(-58,0,33);offset=new Vector3(-.7f,.6f,1);extra=1.4f;break;
            case "oil":case "oilchain":type=29;break;
            case "power":case "night":case "desertgrid":type=47;extra=1.55f;break;
            case "line":case "oreflow":type=30;extra=2.1f;break;
            case "refinery":case "refineryworks":type=59;break;
            case "petrolpipe":type=61;extra=1.5f;break;
            case "tank":type=60;break;
            case "drilling":type=32;break;
            case "metalvat":type=31;break;
            case "windfarm":type=FieldGameplay.WindTurbineId;break;
            case "wall":case "fortwall":type=16;break;
            case "bridge":type=5;break;
            case "car":type=18;break;
            }
            if(map!=0) {
                float angle=(n%5-2)*18;
                offset=Quaternion.Euler(0,angle,0)*offset;
                if(name=="oilchain" || name=="refineryworks" || name=="desertgrid")offset=new Vector3(-.85f,.8f,-.6f);
                if(type==47) offset=new Vector3(.8f,.42f,1);
                if(type==16 || type==0) offset=new Vector3(-.9f,.38f,-.45f);
            }
            hero=Buildable.All.Where(b=>b && b.Type==type).OrderBy(b=>(b.transform.position-near).sqrMagnitude).First().transform;
            if(name=="vehicle" || name=="aircraft") {
                SupplyPlane.SpawnOver(PlayerController.Me);
                var plane=FindFirstObjectByType<SupplyPlane>(); plane.enabled=false;hero=plane.transform;
                hero.position=Site(4,4)+Vector3.up*15; hero.rotation=Quaternion.Euler(0,55,-8);
                offset=new Vector3(.7f,.83f,-1);extra=1.6f;
            } else if(name=="airdrop") {
                SupplyCrate.Drop(Site(5,0)+Vector3.up*7,PlayerController.Me);hero=FindFirstObjectByType<SupplyCrate>().transform;
                hero.GetComponent<SupplyCrate>().enabled=false;offset=new Vector3(.45f,.37f,-1);
            } else if(name=="zombies" || name=="horde" || name=="snowwalker") {
                var kind=name=="snowwalker"?Zombie.Kind.Runner:name=="zombies"?Zombie.Kind.Brute:Zombie.Kind.Normal;
                float z=name=="horde"?17:2;
                hero=Zombie.Create(Site(-16,z),kind).transform;
                for(int j=0;j<5;j++)Zombie.Create(Site(-17-j%3*2,z+2+j),j%2==0?Zombie.Kind.Runner:Zombie.Kind.Normal);
                offset=new Vector3(-.9f,.24f,-.48f);extra=1.6f;
            }
            yield return null;
            Time.timeScale=0;
            foreach(var label in FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
                label.GetComponent<Renderer>().enabled=false;
            var rs=hero.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && !(r is ParticleSystemRenderer) && !(r is LineRenderer) && !(r is TrailRenderer) && !r.GetComponent<TextMesh>()).ToArray();
            var bounds=new Bounds(hero.position,Vector3.zero);
            foreach(var r in rs)bounds.Encapsulate(r.bounds);
            float distance=Mathf.Max(4.5f,Mathf.Max(bounds.size.y*1.52f,Mathf.Max(bounds.size.x,bounds.size.z)*1.13f))*extra;
            if(name=="perimeter") { extra=1.8f;distance*=1.8f;offset=new Vector3(.9f,.65f,.4f); }
            if(name=="sentryline" || name=="defense")offset=new Vector3(.6f,.46f,-.5f);
            if(name=="tower")offset=new Vector3(.4f,.22f,-1);
            if(name=="riverbase")offset=new Vector3(-1,.50f,-.55f);
            if(name=="airdrop") {distance=12; bounds.center=hero.position+Vector3.up*2;offset=new Vector3(.55f,.34f,-1);}
            if(name=="windfarm")offset=new Vector3(-1,.03f,1);
            if(name=="riverbase"){distance=32;offset=new Vector3(1,.54f,-.12f);}
            if(name=="bridge"){offset=new Vector3(.9f,.46f,-.5f);distance*=1.8f;}
            if(name=="aircraft")offset=new Vector3(.5f,.47f,1);
            if(name=="line")distance*=1.35f;
            for(int angleIndex=0;angleIndex<3;angleIndex++) {
            var orbit=Quaternion.Euler(0,angleIndex*111,0)*offset;
            cam.fieldOfView=43;
            cam.transform.position=bounds.center+orbit.normalized*distance;
            var pos=cam.transform.position;pos.y=Mathf.Max(pos.y,GameBootstrap.Hill(pos.x,pos.z)+1.2f);
            cam.transform.position=pos;cam.transform.LookAt(bounds.center);
            cam.transform.position-=cam.transform.right*distance*shift;
            yield return new WaitForEndOfFrame();
            var file=name+"-"+angleIndex;
            CapturePosterFrame(cam,Path.Combine(folder,file+"-scene.png"));
            var visibility=rs.Select(r=>r.forceRenderingOff).ToArray();
            try {
                foreach(var r in rs)r.forceRenderingOff=true;
                CapturePosterFrame(cam,Path.Combine(folder,file+"-back.png"));
            } finally {for(int j=0;j<rs.Length;j++)rs[j].forceRenderingOff=visibility[j];}
            }
            n++;
        }
    }
}
