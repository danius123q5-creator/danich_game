using UnityEngine;
using UnityEngine.Rendering;

public class PowerGenerator : Buildable
{
	private static readonly Vector3 Exhaust = new Vector3(-0.85f, 2.1f, -0.45f);

	private float nextPuff;

	protected override void Awake()
	{
		BuildCost = 260;
		MaxLevel = 1;
		BuildTime = 3.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 420f;
		Health = MaxHealth;
	}

	protected override void Update()
	{
		if (FieldLoad.Active)
		{
			return;
		}
		base.Update();
		if (!Petroleum.Running(this) || Building || BeingMoved || Time.time < nextPuff)
		{
			return;
		}
		Camera main = Camera.main;
		if (ChimneyPuff.Alive >= 45 || main == null || !WorldCuller.VidnoIgroku(base.transform.position) || (main.transform.position - base.transform.position).sqrMagnitude > 8100f)
		{
			nextPuff = Time.time + 0.5f;
			return;
		}
		int have;
		int need;
		bool flag = PowerGrid.StatsAt(base.transform.position, out have, out need) && need > 0;
		nextPuff = Time.time + (flag ? 0.22f : 0.5f) * Random.Range(0.8f, 1.2f);
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(obj);
		Object.Destroy(obj.GetComponent<Collider>());
		obj.name = "GenSmoke";
		obj.transform.position = base.transform.TransformPoint(Exhaust);
		float num = Random.Range(0.18f, 0.28f) * (flag ? 1.2f : 1f);
		obj.transform.localScale = Vector3.one * num;
		float num2 = Random.Range(0.42f, 0.6f);
		GameBootstrap.SetColor(obj, new Color(num2, num2, num2 * 1.02f));
		Renderer component = obj.GetComponent<Renderer>();
		if (component != null)
		{
			component.shadowCastingMode = ShadowCastingMode.Off;
		}
		ChimneyPuff chimneyPuff = obj.AddComponent<ChimneyPuff>();
		chimneyPuff.vel = new Vector3(Random.Range(-0.15f, 0.15f) + 0.35f, Random.Range(1.1f, 1.6f), Random.Range(-0.15f, 0.15f));
		chimneyPuff.start = num;
	}
}
