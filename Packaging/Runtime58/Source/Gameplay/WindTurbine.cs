using UnityEngine;

public sealed class WindTurbine : Buildable
{
    internal const float HubHeight = 42f;
    internal const float BladeRadius = 18f;
    internal const int MetalCost = 300;
    internal const int OutputWatts = 30;
    private Transform rotor;

    protected override void Awake()
    {
        BuildCost = MetalCost;
        MaxLevel = 1;
        BuildTime = 3.5f;
        base.Awake();
    }
    protected override void ApplyLevel()
    {
        MaxHealth = 420f;
        Health = MaxHealth;
    }
    private void LateUpdate()
    {
        if (Building || BeingMoved || visual == null) return;
        if (rotor == null) rotor = visual.Find("Rotor");
        if (rotor != null) rotor.Rotate(0f, 0f, 72f * Time.deltaTime, Space.Self);
    }
}
