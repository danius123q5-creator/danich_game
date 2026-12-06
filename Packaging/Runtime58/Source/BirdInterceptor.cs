using UnityEngine;

public sealed partial class BirdInterceptor : Buildable
{
    private Transform aircraft;
    private Bird target;
    private float nextSearch;
    private bool returning;
    protected override void Awake() { BuildCost=180; BuildTime=2.5f; MaxLevel=1; base.Awake(); }
    protected override void ApplyLevel() { Health=MaxHealth=300; }
    void EnsureAircraft()
    {
        if (!aircraft)
        {
            var go = new GameObject("Interceptor");
            go.transform.SetParent(transform,false);
            Models.BuildInterceptor(go.transform);
            aircraft=go.transform; aircraft.position=transform.position+Vector3.up*1.1f;
        }
    }
    protected override void BuildableTick()
    {
        Vector3 home = transform.position + Vector3.up * 1.1f;
        EnsureAircraft();
        if (!target && !returning && Time.time >= nextSearch)
        {
            nextSearch=Time.time+.4f;
            float nearest=100f*100f;
            foreach (Bird bird in Bird.All)
            {
                if (!bird || !bird.Attacking) continue;
                float distance=(bird.transform.position-home).sqrMagnitude;
                if (distance<nearest) { nearest=distance; target=bird; }
            }
            if(target) Achievements.Unlock("base-p1sun-launch");
        }
        if (target && (!target.Attacking || (target.transform.position-home).sqrMagnitude>140f*140f))
        { target=null; returning=true; }
        Vector3 destination=target ? target.transform.position : home;
        Vector3 delta=destination-aircraft.position;
        if (delta.sqrMagnitude>.001f)
            aircraft.rotation=Quaternion.RotateTowards(aircraft.rotation,Quaternion.LookRotation(delta),420f*Time.deltaTime);
        aircraft.position=Vector3.MoveTowards(aircraft.position,destination,65f*Time.deltaTime);
        if ((destination-aircraft.position).sqrMagnitude>1.2f) return;
        if (target) { target.ShootDown(); target=null; returning=true; nextSearch=Time.time+2; }
        else returning=false;
    }
}
