using UnityEngine;

public class MetalDrill : Buildable, IMetalSource
{
	private const float Cap = 1500f;

	private const float Rate = 60f;

	private float pool;

	private Transform bit;

	private float spin;

	public bool MetalActive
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

	public Transform MetalTransform => base.transform;

	protected override void OnEnable()
	{
		base.OnEnable();
		MetalSources.Add(this);
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		MetalSources.Remove(this);
	}

	protected override void Awake()
	{
		BuildCost = 820;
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
		pool = Mathf.Min(1500f, pool + 60f * Time.deltaTime);
		if (bit == null)
		{
			Transform[] componentsInChildren = GetComponentsInChildren<Transform>();
			foreach (Transform transform in componentsInChildren)
			{
				if (transform.name == "Bit")
				{
					bit = transform;
					break;
				}
			}
		}
		if (bit != null)
		{
			spin += Time.deltaTime * 220f;
			bit.localRotation = Quaternion.Euler(0f, spin, 0f);
		}
	}

	public float DrawMetal(float amount)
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
