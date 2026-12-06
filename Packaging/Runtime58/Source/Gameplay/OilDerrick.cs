using UnityEngine;

public class OilDerrick : Buildable, IOilSource
{
	private const float Cap = 280f;

	private const float Rate = 6f;

	private float pool;

	private Transform beam;

	private float nod;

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
		if (beam == null)
		{
			Transform[] componentsInChildren = GetComponentsInChildren<Transform>();
			foreach (Transform transform in componentsInChildren)
			{
				if (transform.name == "Beam")
				{
					beam = transform;
					break;
				}
			}
		}
		if (beam != null)
		{
			nod += Time.deltaTime * 1.6f;
			beam.localRotation = Quaternion.Euler(Mathf.Sin(nod) * 13f, 0f, 0f);
		}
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
