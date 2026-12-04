using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Compiled against the published 5.7.1.1 Mono player (see Build.ps1).
public static class FieldGameplay
{
    public const int BatteryId = 58;
    public const float ImpactRadius = 35f;

    public static int PlacementOil(int metal,int type)
    {
        return type==BatteryId ? 210 : metal<=0 ? 0 : Mathf.Max(1,Mathf.RoundToInt(metal*.3f));
    }

    public static Vector3 Steer(Vector3 desired,EnemyDrone drone)
    {
        return Vector3.RotateTowards(drone.transform.forward,desired,3.5f*Time.deltaTime,0).normalized;
    }

    public static void Catalogue(ref string[] ru, ref string[] en, ref int[] costs,
        ref string[] desc, ref string[] descEn, int[][] groups)
    {
        if (ru.Length != BatteryId || desc.Length != 57)
            throw new InvalidOperationException("Unexpected 5.7.1.1 building catalogue");
        Append(ref desc, "РСЗО выпускает залп из десяти ракет по скоплению зомби. Требуется питание.");
        Append(ref descEn, "Grid-powered launcher. Fires ten rockets at a group of zombies.");
        Append(ref ru, "БАЛЛИСТИЧЕСКАЯ РАКЕТА");
        Append(ref en, "BALLISTIC MISSILE");
        Append(ref desc, "Вертикальный старт. Через 20 секунд пять ракет снижаются над целью. Каждый взрыв поражает всех в радиусе 35 м, включая своих.");
        Append(ref descEn, "Vertical launch. After 20 seconds five missiles descend. Each blast damages everyone within 35 m, including allies.");
        Append(ref costs, 900);
        Append(ref groups[6], BatteryId);
    }

    static void Append<T>(ref T[] array, T value)
    {
        Array.Resize(ref array, array.Length + 1);
        array[array.Length - 1] = value;
    }

    static Vector2? cataloguePress;
    public static Vector2? ContentPoint(Rect view,Vector2 mouse,Vector2 scroll)
    {
        return view.Contains(mouse) ? (Vector2?)(mouse-view.position+scroll) : null;
    }

    // Capture in viewport coordinates before BeginScrollView consumes the pointer event.
    public static void CatalogueInput(Vector2 scroll)
    {
        var e=Event.current;
        var view=new Rect(UI.W*.46f,UI.H*.105f,UI.W*.5f-24,UI.H*.78f);
        cataloguePress=GUI.enabled && e.type==EventType.MouseDown && e.button==0
            ? ContentPoint(view,e.mousePosition,scroll) : null;
    }

    public static bool Choose(Rect rect,string text,GUIStyle style)
    {
        bool pressed=GUI.enabled && cataloguePress.HasValue && rect.Contains(cataloguePress.Value);
        if(pressed) { cataloguePress=null; Event.current.Use(); }
        return EngineerUI.Button(rect,text,style) || pressed;
    }

    public static float ConstructionScale(float end,float buildTime)
    {
        return Mathf.SmoothStep(.3f,1,1-(end-Time.time)/Mathf.Max(.01f,buildTime));
    }

    public static Vector3 Flight(Vector3 start, Vector3 end, float t)
    {
        t = Mathf.Clamp01(t);
        float u = t * t * (3f - 2f * t);
        Vector3 point = Vector3.Lerp(start, end + Vector3.up * .4f, u);
        float clearance = GameBootstrap.Hill(point.x, point.z) + 11f;
        float lift = Mathf.SmoothStep(0, 1, t / .26f) * Mathf.SmoothStep(0, 1, (1 - t) / .29f);
        point.y += Mathf.Max(0, clearance - point.y) * lift;
        return point;
    }

    public static GameObject Part(Transform parent, string name, PrimitiveType shape, Vector3 pos, Vector3 size, Color color)
    {
        var part = GameObject.CreatePrimitive(shape);
        part.name = name;
        var collider = part.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = pos;
        part.transform.localScale = size;
        GameBootstrap.SetColor(part, color);
        FieldSurfaces.Apply(part.GetComponent<Renderer>());
        return part;
    }

    public static Buildable Battery(GameObject root) { return root.AddComponent<ClusterBattery>(); }
    public static GameObject BatteryModel(int level)
    {
        var root = new GameObject("ClusterBatteryModel");
        var t = root.transform;
        Part(t,"Concrete footing",PrimitiveType.Cube,Vector3.up * .23f,new Vector3(4,.46f,4),new Color(.48f,.49f,.46f));
        for (int i = 0; i < 4; i++) {
            Vector3 p = Quaternion.Euler(0, i*90, 0) * new Vector3(1.4f,1.25f,0);
            Part(t,"Steel launch guide",PrimitiveType.Cube,p,new Vector3(.3f,2,.3f),new Color(.32f,.36f,.29f));
        }
        Body(t, Vector3.up * 3.3f, 1f);
        return root;
    }

    public static Transform Body(Transform parent, Vector3 localPosition, float scale)
    {
        var rocket = new GameObject("Flight body").transform;
        rocket.SetParent(parent,false);
        rocket.localPosition = localPosition;
        Part(rocket,"Painted steel",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.9f,2.1f,.9f),new Color(.55f,.58f,.44f));
        Part(rocket,"Nose cap",PrimitiveType.Sphere,Vector3.up*2.05f,new Vector3(.9f,1.2f,.9f),new Color(.72f,.32f,.18f));
        for (int i=0;i<4;i++) {
            var rotation = Quaternion.Euler(0,i*90,0);
            var fin = Part(rocket,"Steel fin",PrimitiveType.Cube,rotation*new Vector3(.5f,-1.65f,0),new Vector3(.55f,.85f,.12f),Color.gray);
            fin.transform.localRotation = rotation;
        }
        rocket.localScale = Vector3.one * scale;
        return rocket;
    }

    public static void AirPop(Component target)
    {
        var p = target.transform.position;
        Effects.Fireball(p,2.6f);
        Effects.Shockwave(p,5);
        Effects.SmokePlume(p,1.6f);
    }

    public static void Shock(Vector3 point)
    {
        Effects.Shockwave(point,6f);
        FieldGeometry.Blast(point,3.2f);
    }

    public static void Strike(Vector3 point)
    {
        Effects.Explosion(point);
        Effects.Fireball(point,10);
        Effects.Shockwave(point,ImpactRadius);
        Effects.SmokePlume(point,6);
        FieldGeometry.Blast(point,ImpactRadius);
        foreach(var zombie in Zombie.All.ToArray())
            if(InRange(zombie,point)) zombie.TakeDamage(1200,Lang.T("баллистическая ракета","ballistic missile"));
        foreach (var b in Buildable.All.ToArray())
            if (InRange(b,point)) b.TakeDamage(1200);
        foreach (var player in PlayerController.All.ToArray())
            if (InRange(player,point)) player.TakeDamage(1200);
        foreach (var pawn in AllyPawn.All.ToArray())
            if (InRange(pawn,point)) Object.Destroy(pawn.gameObject);
        foreach (var core in Object.FindObjectsByType<Core>(FindObjectsSortMode.None))
            if (InRange(core,point)) core.TakeDamage(1200);
        foreach (var drone in Object.FindObjectsByType<EnemyDrone>(FindObjectsSortMode.None))
            if (InRange(drone,point)) drone.ShootDown();
        foreach (var bird in Object.FindObjectsByType<Bird>(FindObjectsSortMode.None))
            if (InRange(bird,point)) bird.ShootDown(true);
        foreach (var bomber in Object.FindObjectsByType<Bomber>(FindObjectsSortMode.None))
            if (InRange(bomber,point)) bomber.CrashDown();
        foreach (var vehicle in Object.FindObjectsByType<TrainRaiderVehicle>())
            if (InRange(vehicle,point)) vehicle.TakeDamage(1200);
    }

    static bool InRange(Component actor, Vector3 point)
    {
        return actor && (actor.transform.position-point).sqrMagnitude <= ImpactRadius*ImpactRadius;
    }

    public static void Built(Buildable b, Transform visual)
    {
        FieldGeometry.Building(b,visual);
        if (b.Building && !b.GetComponent<Worksite>()) b.gameObject.AddComponent<Worksite>().Init(b,visual);
    }

    public static void Death(Zombie z)
    {
        if (z.GetComponent<TrainSandSnake>()) return;
        var t = z.transform;
        float scale = Mathf.Clamp(t.lossyScale.y,.65f,2.5f);
        Color coat = new Color(.29f,.34f,.25f), hide = new Color(.49f,.52f,.36f);
        var source = z.GetComponentInChildren<MeshRenderer>();
        if (source && source.sharedMaterial && source.sharedMaterial.HasProperty("_Color"))
            coat = source.sharedMaterial.color;
        Limb(t,scale,"Head",new Vector3(0,1.7f,0),new Vector3(.36f,.42f,.35f),hide);
        Limb(t,scale,"Torso",new Vector3(0,1.16f,0),new Vector3(.52f,.65f,.32f),coat);
        for (int side=-1;side<=1;side+=2) {
            Limb(t,scale,"Arm",new Vector3(side*.37f,1.14f,0),new Vector3(.17f,.58f,.19f),hide);
            Limb(t,scale,"Leg",new Vector3(side*.16f,.48f,0),new Vector3(.21f,.68f,.24f),coat*.78f);
        }
    }

    static void Limb(Transform t,float scale,string name,Vector3 offset,Vector3 size,Color color)
    {
        color.a=1;
        FieldFragments.Spawn(name,t.position+t.rotation*(offset*scale),t.rotation,size*scale,color,
            t.rotation*(new Vector3(offset.x*5,2.3f,0)+UnityEngine.Random.insideUnitSphere*1.7f));
    }
}

public sealed class ClusterBattery : Buildable
{
    float ready;
    protected override void Awake() { BuildCost=900; MaxLevel=1; BuildTime=5; base.Awake(); }
    protected override void ApplyLevel() { Health=MaxHealth=520; }
    protected override void BuildableTick()
    {
        if (Time.time < ready) return;
        ready=Time.time+1;
        Zombie target=null;
        float best=float.PositiveInfinity;
        foreach (var z in Zombie.All) {
            if (!z || z.Defeated || z.IsPuppet || (GameRoot.IsZvZ && z.team==Team)) continue;
            float d=(z.transform.position-transform.position).sqrMagnitude;
            if (d<best) { best=d; target=z; }
        }
        if (!target) return;
        ready=Time.time+60;
        ClusterFlight.Launch(transform.position,target.transform.position);
    }
}

public sealed class ClusterFlight : MonoBehaviour
{
    Vector3 origin, destination;
    readonly Vector3[] impacts = new Vector3[5];
    readonly Transform[] children = new Transform[5];
    Transform carrier;
    Transform vapor;
    float age;
    bool cloud;
    public static void Launch(Vector3 start,Vector3 end)
    {
        var go=new GameObject("Cluster missile flight");
        go.transform.SetParent(GameBootstrap.World,false);
        var flight=go.AddComponent<ClusterFlight>();
        flight.origin=start+Vector3.up*3.3f;
        flight.destination=end;
        flight.carrier=FieldGameplay.Body(go.transform,Vector3.zero,1);
        flight.carrier.position=flight.origin;
        Effects.SmokePlume(start,3);
        for(int i=0;i<5;i++) {
            var p=end+(i==0 ? Vector3.zero : Quaternion.Euler(0,(i-1)*90,0)*Vector3.forward*17);
            p.y=GameBootstrap.Hill(p.x,p.z);
            flight.impacts[i]=p;
        }
    }
    void Update()
    {
        age+=Time.deltaTime;
        if (age<3) { carrier.position=origin+Vector3.up*(145*Mathf.Pow(age/3,1.5f)); return; }
        Vector3 sky=destination+Vector3.up*145;
        if (!cloud) {
            cloud=true;
            Destroy(carrier.gameObject);
            for (int i=0;i<5;i++) Effects.SmokePlume(Vector3.Lerp(origin+Vector3.up*145,sky,i*.25f),4);
            Effects.Shockwave(sky,16);
            vapor=new GameObject("High altitude condensation").transform;
            vapor.SetParent(transform,false);
            vapor.position=sky;
            var ps=vapor.gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main; main.loop=false; main.startLifetime=18; main.startSpeed=.9f;
            main.startSize=4; main.startColor=new Color(.85f,.92f,.98f,.45f);
            var emission=ps.emission; emission.rateOverTime=0;
            var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=5;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=CondensationMaterial();
            var fade=ps.colorOverLifetime; fade.enabled=true;
            Gradient gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(.1f,0),new GradientAlphaKey(.65f,.16f),new GradientAlphaKey(0,1)});
            fade.color=gradient;
            ps.Play(); ps.Emit(48);
        }
        if (age<20) return;
        for(int i=0;i<5;i++) {
            float t=(age-20-i*.13f)/1.45f;
            if (t<0 || float.IsPositiveInfinity(impacts[i].y)) continue;
            if (!children[i]) {
                children[i]=FieldGameplay.Body(transform,Vector3.zero,.55f);
                children[i].rotation=Quaternion.FromToRotation(Vector3.up,impacts[i]-sky);
            }
            children[i].position=Vector3.Lerp(sky,impacts[i],Mathf.Clamp01(t*t));
            if (t>=1) {
                FieldGameplay.Strike(impacts[i]);
                impacts[i].y=float.PositiveInfinity;
                Destroy(children[i].gameObject);
            }
        }
        if(age>22) Destroy(gameObject);
    }
    static Material mist;
    static Material CondensationMaterial()
    {
        if(mist) return mist;
        mist=new Material(Shader.Find("Sprites/Default"));
        var tile=new Texture2D(32,32,TextureFormat.RGBA32,false);
        var pixels=new Color[32*32];
        for(int y=0;y<32;y++) for(int x=0;x<32;x++) {
            float d=new Vector2((x-15.5f)/15.5f,(y-15.5f)/15.5f).sqrMagnitude;
            pixels[y*32+x]=new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-d),2));
        }
        tile.SetPixels(pixels);tile.Apply(false,true);
        mist.mainTexture=tile;
        return mist;
    }
}

public sealed class Worksite : MonoBehaviour
{
    Buildable building;
    GameObject tools;
    Transform hammer;
    public void Init(Buildable b,Transform visual)
    {
        building=b;
        var bounds=new Bounds(transform.position,Vector3.one);
        foreach(var r in visual.GetComponentsInChildren<MeshRenderer>())
            bounds.Encapsulate(r.bounds);
        tools=new GameObject("Construction supplies");
        tools.transform.SetParent(transform,false);
        tools.transform.localPosition=Vector3.right*(Mathf.Clamp(bounds.extents.x/.3f,.85f,5)+.85f);
        var t=tools.transform;
        Color wood=new Color(.56f,.38f,.2f), iron=new Color(.36f,.39f,.4f);
        for(int i=0;i<2;i++) {
            Vector3 p=new Vector3(0,.28f,i*.84f);
            FieldGameplay.Part(t,"Timber crate",PrimitiveType.Cube,p,new Vector3(.94f,.55f,.66f),wood);
            for(int j=-1;j<=1;j+=2)
                FieldGameplay.Part(t,"Steel strap",PrimitiveType.Cube,p+Vector3.right*(j*.29f),new Vector3(.05f,.57f,.68f),iron);
        }
        hammer=new GameObject("Hammer").transform;
        hammer.SetParent(t,false);
        hammer.localPosition=new Vector3(-.22f,.64f,.1f);
        FieldGameplay.Part(hammer,"Wood handle",PrimitiveType.Cube,Vector3.up*.24f,new Vector3(.065f,.5f,.065f),wood);
        FieldGameplay.Part(hammer,"Steel hammer head",PrimitiveType.Cube,Vector3.up*.5f,new Vector3(.3f,.13f,.13f),iron);
        FieldGameplay.Part(t,"Steel wrench",PrimitiveType.Cube,new Vector3(.18f,.6f,.88f),new Vector3(.08f,.06f,.4f),iron);
    }
    void Update()
    {
        if (!building || !building.Building) { if(tools) Destroy(tools); Destroy(this); return; }
        hammer.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-75,25,.5f+.5f*Mathf.Cos(Time.time*10)));
    }
}
