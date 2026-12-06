using System.Collections.Generic;
using UnityEngine;

public class ProxyMine : Buildable
{
	private static readonly List<Zombie> _near = new List<Zombie>();

	private static readonly List<Zombie> _nearBlast = new List<Zombie>();

	private float triggerRadius = 1.8f;

	private float blastRadius = 5f;

	private bool exploded;

	private float nextCheck;

	public float RadiusSrabatyvaniya => triggerRadius;

	public bool Vzorvana => exploded;

	public override bool IsTrap => true;

	private new void OnEnable()
	{
		if (!MineGrid.All.Contains(this))
		{
			MineGrid.All.Add(this);
			MineGrid.Poshevelili();
		}
	}

	private new void OnDisable()
	{
		MineGrid.All.Remove(this);
		MineGrid.Poshevelili();
	}

	protected override void Awake()
	{
		BuildCost = 8;
		MaxLevel = 1;
		BuildTime = 1f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 60f;
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
	}

	public void Podorvi()
	{
		Detonate();
	}

	private void Detonate()
	{
		if (exploded)
		{
			return;
		}
		exploded = true;
		MineGrid.All.Remove(this);
		MineGrid.Poshevelili();
		Effects.Explosion(base.transform.position + Vector3.up * 0.3f);
		ZombieGrid.Near(base.transform.position, blastRadius, _nearBlast);
		foreach (Zombie item in _nearBlast)
		{
			if ((item.transform.position - base.transform.position).magnitude < blastRadius)
			{
				Effects.Explosion(item.transform.position + Vector3.up * 0.6f);
				item.TakeDamage(999999f);
			}
		}
		EmitDestructionVoxels();
		Object.Destroy(base.gameObject);
	}
}
