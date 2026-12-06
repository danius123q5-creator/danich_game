using System.Collections.Generic;
using UnityEngine;

public class Mine : Buildable
{
	private static readonly List<Zombie> _near = new List<Zombie>();

	private float wireLength = 8f;

	private float tripDist = 1.4f;

	private float blastRadius = 6f;

	private bool exploded;

	private Vector3 wireEnd;

	private LineRenderer line;

	private GameObject anchor;

	public override bool IsTrap => true;

	protected override void Awake()
	{
		BuildCost = 60;
		MaxLevel = 2;
		BuildTime = 1.5f;
		base.Awake();
		line = base.gameObject.AddComponent<LineRenderer>();
		line.startWidth = 0.05f;
		line.endWidth = 0.05f;
		line.material = new Material(GameBootstrap.LineShader());
		line.startColor = Color.red;
		line.endColor = Color.red;
		line.enabled = false;
	}

	protected override void ApplyLevel()
	{
		if (Mathf.Clamp(Level, 1, 2) == 1)
		{
			MaxHealth = 80f;
			blastRadius = 6f;
		}
		else
		{
			MaxHealth = 120f;
			blastRadius = 8.5f;
		}
		Health = MaxHealth;
	}

	protected override void OnActivated()
	{
		wireEnd = base.transform.position + base.transform.forward * wireLength;
		wireEnd.y = GameBootstrap.Hill(wireEnd.x, wireEnd.z);
		if (anchor == null)
		{
			anchor = Models.BuildMine(Mathf.Clamp(Level, 1, 2));
			anchor.transform.position = wireEnd;
			anchor.transform.rotation = base.transform.rotation;
		}
		if (line != null)
		{
			line.enabled = true;
			line.SetPosition(0, base.transform.position + Vector3.up * 0.2f);
			line.SetPosition(1, wireEnd + Vector3.up * 0.2f);
		}
	}

	protected override void BuildableTick()
	{
		if (exploded)
		{
			return;
		}
		ZombieGrid.Near(base.transform.position, Vector3.Distance(base.transform.position, wireEnd) + tripDist, _near);
		foreach (Zombie item in _near)
		{
			if (DistToSegment2D(item.transform.position, base.transform.position, wireEnd) < tripDist)
			{
				Detonate();
				break;
			}
		}
	}

	private void Detonate()
	{
		if (exploded)
		{
			return;
		}
		exploded = true;
		Vector3[] array = new Vector3[2]
		{
			base.transform.position,
			wireEnd
		};
		foreach (Vector3 vector in array)
		{
			Effects.Explosion(vector + Vector3.up * 0.4f);
			ZombieGrid.Near(vector, blastRadius, _near);
			foreach (Zombie item in _near)
			{
				if ((item.transform.position - vector).magnitude < blastRadius)
				{
					Effects.Explosion(item.transform.position + Vector3.up * 0.6f);
					item.TakeDamage(999999f, Lang.T("мина", "mine"));
				}
			}
		}
		if (anchor != null)
		{
			Object.Destroy(anchor);
		}
		EmitDestructionVoxels();
		Object.Destroy(base.gameObject);
	}

	private void OnDestroy()
	{
		if (anchor != null)
		{
			Object.Destroy(anchor);
		}
	}

	private static float DistToSegment2D(Vector3 p, Vector3 a, Vector3 b)
	{
		Vector2 vector = new Vector2(p.x, p.z);
		Vector2 vector2 = new Vector2(a.x, a.z);
		Vector2 vector3 = new Vector2(b.x, b.z) - vector2;
		float sqrMagnitude = vector3.sqrMagnitude;
		float num = ((sqrMagnitude > 0f) ? Mathf.Clamp01(Vector2.Dot(vector - vector2, vector3) / sqrMagnitude) : 0f);
		return Vector2.Distance(vector, vector2 + vector3 * num);
	}
}
