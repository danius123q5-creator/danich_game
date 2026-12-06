using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Searchlight : Buildable
{
	private Transform head;

	private Light spot;

	private GameObject beam;

	private Renderer lens;

	private static Material lensOn;

	private static Material lensOff;

	private float sweep;

	private float nextScan;

	private Transform target;

	private static readonly List<Transform> air = new List<Transform>();

	private static float airFrame = -1f;

	private const float Range = 130f;

	public static readonly List<Searchlight> Lights = new List<Searchlight>();

	private static Mesh cone;

	public bool On { get; private set; }

	protected override void OnEnable()
	{
		base.OnEnable();
		if (!Lights.Contains(this))
		{
			Lights.Add(this);
		}
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		Lights.Remove(this);
	}

	public static float AirAccuracy(Vector3 pos)
	{
		float night = DayNight.Night01;
		if (night <= 0f)
		{
			return 1f;
		}
		bool flag = false;
		foreach (Searchlight light in Lights)
		{
			if (light != null && light.On && (light.transform.position - pos).sqrMagnitude <= 25f)
			{
				flag = true;
				break;
			}
		}
		return Mathf.Lerp(1f, flag ? 0.8f : 0.55f, night);
	}

	protected override void Awake()
	{
		BuildCost = 160;
		MaxLevel = 1;
		BuildTime = 3f;
		base.Awake();
		sweep = UnityEngine.Random.Range(0f, 360f);
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 260f;
		Health = MaxHealth;
	}

	protected override void Update()
	{
		if (FieldLoad.Active)
		{
			return;
		}
		base.Update();
		if (head == null)
		{
			Transform[] componentsInChildren = GetComponentsInChildren<Transform>();
			foreach (Transform transform in componentsInChildren)
			{
				if (transform.name == "Head")
				{
					head = transform;
					break;
				}
			}
			if (head == null)
			{
				return;
			}
			spot = null;
			beam = null;
			lens = null;
			Renderer[] componentsInChildren2 = head.GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren2)
			{
				if (renderer.name == "Lens")
				{
					lens = renderer;
				}
			}
		}
		bool flag = (On = !Building && !BeingMoved && DayNight.Night01 > 0.3f && !base.NoGridPower);
		EnsureBeam();
		spot.enabled = flag;
		beam.SetActive(flag);
		if (lens != null)
		{
			if (lensOn == null)
			{
				lensOn = StreetLamp.Unlit(new Color(1f, 0.97f, 0.85f));
				lensOff = StreetLamp.Unlit(new Color(0.3f, 0.32f, 0.35f));
			}
			Material material = (flag ? lensOn : lensOff);
			if (lens.sharedMaterial != material)
			{
				lens.sharedMaterial = material;
			}
		}
		Quaternion to;
		if (!flag)
		{
			to = base.transform.rotation * Quaternion.Euler(-10f, 0f, 0f);
		}
		else
		{
			if (Time.time >= nextScan)
			{
				nextScan = Time.time + 0.5f;
				target = NearestAir();
			}
			if (target != null)
			{
				to = Quaternion.LookRotation(target.position - head.position);
			}
			else
			{
				sweep += 22f * Time.deltaTime;
				to = Quaternion.Euler(-55f - 15f * Mathf.Sin(Time.time * 0.37f + sweep * 0.01f), sweep, 0f);
			}
		}
		head.rotation = Quaternion.RotateTowards(head.rotation, to, ((target != null) ? 120f : 60f) * Time.deltaTime);
	}

	private void EnsureBeam()
	{
		if (!(spot != null) || !(beam != null))
		{
			GameObject gameObject = new GameObject("SearchSpot");
			gameObject.transform.SetParent(head, worldPositionStays: false);
			gameObject.transform.localPosition = new Vector3(0f, 0f, 0.6f);
			spot = gameObject.AddComponent<Light>();
			spot.type = LightType.Spot;
			spot.spotAngle = 11f;
			spot.range = 130f;
			spot.intensity = 9f;
			spot.color = new Color(1f, 0.97f, 0.88f);
			spot.shadows = LightShadows.None;
			beam = new GameObject("Beam");
			beam.transform.SetParent(head, worldPositionStays: false);
			beam.transform.localPosition = new Vector3(0f, 0f, 0.6f);
			beam.AddComponent<MeshFilter>().sharedMesh = ConeMesh();
			MeshRenderer meshRenderer = beam.AddComponent<MeshRenderer>();
			FieldScene.Changed(meshRenderer);
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			GameBootstrap.MakeGhost(beam, new Color(1f, 0.97f, 0.8f, 0.035f));
		}
	}

	private static Mesh ConeMesh()
	{
		if (cone != null)
		{
			return cone;
		}
		Vector3[] array = new Vector3[40];
		List<int> list = new List<int>();
		for (int i = 0; i < 20; i++)
		{
			float f = (float)i * MathF.PI * 2f / 20f;
			array[i] = new Vector3(Mathf.Cos(f) * 0.45f, Mathf.Sin(f) * 0.45f, 0f);
			array[i + 20] = new Vector3(Mathf.Cos(f) * 7f, Mathf.Sin(f) * 7f, 70f);
		}
		for (int j = 0; j < 20; j++)
		{
			int num = (j + 1) % 20;
			list.AddRange(new int[6]
			{
				j,
				j + 20,
				num,
				num,
				j + 20,
				num + 20
			});
			list.AddRange(new int[6]
			{
				j,
				num,
				j + 20,
				num,
				num + 20,
				j + 20
			});
		}
		cone = new Mesh
		{
			name = "SearchBeam",
			vertices = array,
			triangles = list.ToArray()
		};
		cone.RecalculateNormals();
		return cone;
	}

	private Transform NearestAir()
	{
		if (airFrame != (float)Time.frameCount)
		{
			airFrame = Time.frameCount;
			air.Clear();
			foreach (Bomber item in Bomber.All)
			{
				if (item != null)
				{
					air.Add(item.transform);
				}
			}
			foreach (EnemyDrone item2 in EnemyDrone.All)
			{
				if (item2 != null)
				{
					air.Add(item2.transform);
				}
			}
			foreach (Bird item3 in Bird.All)
			{
				if (item3 != null)
				{
					air.Add(item3.transform);
				}
			}
		}
		Transform result = null;
		float num = 16900f;
		foreach (Transform item4 in air)
		{
			if (item4 == null)
			{
				continue;
			}
			Vector3 vector = item4.position - base.transform.position;
			if (!(vector.y < 4f))
			{
				float sqrMagnitude = vector.sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = item4;
				}
			}
		}
		return result;
	}
}
