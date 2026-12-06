using UnityEngine;

public class BladeTrap : Buildable
{
	private float radius = 3f;

	private float damage = 18f;

	private float rate = 0.2f;

	private float spin = 760f;

	private float next;

	private Transform rotor;

	public override bool IsTrap => false;

	protected override void Awake()
	{
		BuildCost = 450;
		MaxLevel = 3;
		UpgradeCost = 300;
		BuildTime = 2.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 400f;
			damage = 18f;
			radius = 3f;
			rate = 0.2f;
			spin = 760f;
			break;
		case 2:
			MaxHealth = 520f;
			damage = 30f;
			radius = 3.6f;
			rate = 0.17f;
			spin = 920f;
			break;
		default:
			MaxHealth = 650f;
			damage = 46f;
			radius = 4.2f;
			rate = 0.14f;
			spin = 1100f;
			break;
		}
		Health = MaxHealth;
	}

	protected override void Update()
	{
		if (FieldLoad.Active)
		{
			return;
		}
		base.Update();
		if (!Building && !base.IsPuppet)
		{
			if (rotor == null)
			{
				rotor = FindRotor();
			}
			if (rotor != null)
			{
				rotor.Rotate(Vector3.up, spin * Time.deltaTime, Space.Self);
			}
		}
	}

	private Transform FindRotor()
	{
		Transform[] componentsInChildren = GetComponentsInChildren<Transform>();
		foreach (Transform transform in componentsInChildren)
		{
			if (transform.name == "Rotor")
			{
				return transform;
			}
		}
		return null;
	}

	protected override void BuildableTick()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + rate;
		float num = radius * radius;
		bool flag = false;
		Vector3 position = base.transform.position;
		foreach (Zombie item in Zombie.All)
		{
			if (!(item == null) && (!GameRoot.IsZvZ || item.team != Team) && !((item.transform.position - position).sqrMagnitude > num))
			{
				item.TakeDamage(damage);
				flag = true;
			}
		}
		if (flag)
		{
			Effects.Burst(position + Vector3.up * 0.6f, new Color(1f, 0.85f, 0.3f), 6);
		}
	}
}
