using UnityEngine;

public class Flamethrower : Buildable
{
	private float range = 8f;

	private float dps = 90f;

	private const float Tick = 0.1f;

	private float nextTick;

    private float flameBudget;
    private Light muzzleLight;

    private void LateUpdate()
    {
        if (muzzleLight && (Time.frameCount != lastFlameFrame || !NearEffects.Visible(muzzleLight.transform.position, 1f)))
            muzzleLight.enabled = false;
    }

    private int lastFlameFrame = -1;

    private void ShowFlame()
    {
        Transform nozzle = visual ? visual : transform;
        flameBudget = Mathf.Min(9f, flameBudget + Mathf.Min(Time.deltaTime, .1f) * 89f);
        int count = (int)flameBudget;
        flameBudget -= count;
        if (!WeaponFireVisuals.Jet(nozzle, range, count)) return;
        lastFlameFrame = Time.frameCount;
        if (!muzzleLight) {
            var lamp = new GameObject("Flame nozzle glow");
            lamp.transform.SetParent(transform, false);
            muzzleLight = lamp.AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.shadows = LightShadows.None;
            muzzleLight.renderMode = LightRenderMode.ForceVertex;
            muzzleLight.color = new Color(1f, .43f, .09f);
            muzzleLight.range = 5.5f;
        }
        muzzleLight.transform.position = nozzle.TransformPoint(new Vector3(0, 1.05f, 1.65f));
        muzzleLight.intensity = 2.6f + .75f * Mathf.Sin(Time.time * 27f + GetInstanceID());
        muzzleLight.enabled = NearEffects.Visible(muzzleLight.transform.position, 1f);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (muzzleLight) muzzleLight.enabled = false;
        flameBudget = 0f;
    }

	public override bool IsTrap => false;

	protected override void Awake()
	{
		BuildCost = 220;
		MaxLevel = 3;
		UpgradeCost = 160;
		BuildTime = 2.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 360f;
			range = 12f;
			dps = 90f;
			break;
		case 2:
			MaxHealth = 460f;
			range = 15f;
			dps = 150f;
			break;
		default:
			MaxHealth = 560f;
			range = 18f;
			dps = 220f;
			break;
		}
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		Vector3 vector = base.transform.position + Vector3.up * 1.2f;
		Zombie zombie = Nearest();
		if (zombie != null)
		{
			Vector3 vector2 = zombie.transform.position - vector;
			vector2.y = 0f;
			if (vector2.sqrMagnitude > 0.01f)
			{
				base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.LookRotation(vector2.normalized), 8f * Time.deltaTime);
			}
		}
		if (Time.time >= nextTick)
		{
			nextTick = Time.time + 0.1f;
			float num2 = range * range;
			foreach (Zombie item in Zombie.All)
			{
				if (!(item == null) && !item.IsPuppet && (!GameRoot.IsZvZ || item.team != Team))
				{
					Vector3 vector3 = item.transform.position - vector;
					vector3.y = 0f;
					if (!(vector3.sqrMagnitude > num2))
					{
						item.TakeDamage(dps * 0.1f, Lang.T("огнемёт", "flamethrower"));
					}
				}
			}
		}
		if (zombie != null) ShowFlame();
	}

	private Zombie Nearest()
	{
		Zombie result = null;
		float num = range * range * 1.5f;
		foreach (Zombie item in Zombie.All)
		{
			if (!(item == null) && !item.IsPuppet && (!GameRoot.IsZvZ || item.team != Team))
			{
				float sqrMagnitude = (item.transform.position - base.transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}
}
