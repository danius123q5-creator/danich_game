using UnityEngine;

public class OilDerrick : Buildable, IOilSource
{
	private const float Cap = 280f;

	private const float Rate = 6f;

	private float pool;

	public bool OilActive
	{
		get
		{
			if (!Building)
			{
				return !base.IsPuppet;
			}
			return false;
		}
	}

	public Transform OilTransform => base.transform;

	protected override void OnEnable()
	{
		base.OnEnable();
		OilSources.Add(this);
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		OilSources.Remove(this);
	}

	protected override void Awake()
	{
		BuildCost = 870;
		MaxLevel = 1;
		BuildTime = 4f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 700f;
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		pool = Mathf.Min(280f, pool + 6f * Time.deltaTime);
		}

	public float DrawOil(float amount)
	{
		if (pool <= 0f || amount <= 0f)
		{
			return 0f;
		}
		float num = Mathf.Min(amount, pool);
		pool -= num;
		return num;
	}
}
