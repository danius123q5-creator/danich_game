using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class PowerLinks : MonoBehaviour
{
	private class Link
	{
		public Buildable Feeder;

		public int State = -1;

		public Vector3 From;

		public Vector3 To;

		public GameObject Wire;

		public GameObject Lamp;
	}

	private const float TermY = 1.4f;

	private static readonly Color On = new Color(1f, 0.82f, 0.18f);

	private static readonly Color OnLamp = new Color(0.25f, 1f, 0.35f);

	private static readonly Color Off = new Color(0.9f, 0.16f, 0.1f);

	private readonly Dictionary<Buildable, Link> links = new Dictionary<Buildable, Link>();

	private readonly List<Buildable> gone = new List<Buildable>();

	private readonly HashSet<Buildable> seen = new HashSet<Buildable>();

	private float next;

	private static Material lampMat;

	private static float legendUntil;

	private GUIStyle legendSt;

	private const bool LegendEnabled = false;

	private bool wasBuild;

	private readonly List<Buildable> gnodes = new List<Buildable>();

	private readonly Dictionary<long, GameObject> gwires = new Dictionary<long, GameObject>();

	private readonly HashSet<long> gwant = new HashSet<long>();

	private readonly Dictionary<long, Buildable[]> gpair = new Dictionary<long, Buildable[]>();

	private readonly Dictionary<long, Vector3[]> gends = new Dictionary<long, Vector3[]>();

	private float nextGrid;

	private static int cursorType = -1;

	private static bool cursorShow;

	private static Vector3 cursorPos;

	private static int cursorFrame = -10;

	private const int Seg = 72;

	private static readonly Color CoverC = new Color(1f, 0.85f, 0.2f);

	private static readonly Color FeedC = new Color(0.3f, 1f, 0.35f);

	private static readonly Color LinkC = new Color(0.35f, 0.8f, 1f);

	private readonly List<LineRenderer> pool = new List<LineRenderer>();

	private int used;

	private readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();

	private static bool BuildModeNow
	{
		get
		{
			if (cursorType >= 0)
			{
				return Time.frameCount - cursorFrame <= 2;
			}
			return false;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Spawn()
	{
		GameObject obj = new GameObject("PowerLinks");
		obj.AddComponent<PowerLinks>();
		UnityEngine.Object.DontDestroyOnLoad(obj);
	}

	public static void ShowLegend()
	{
		legendUntil = Time.time + 0.25f;
	}

	private void OnGUI()
	{
	}

	private void Update()
	{
		long t = HitchProbe.T();
		UpdateBody();
		HitchProbe.Add("провода", t);
	}

	private void UpdateBody()
	{
		bool buildModeNow = BuildModeNow;
		if (buildModeNow != wasBuild)
		{
			wasBuild = buildModeNow;
			next = 0f;
		}
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 0.5f;
		try
		{
			Tick();
		}
		catch
		{
		}
	}

	private static bool IsNode(int t)
	{
		if (t != 47 && t != 48)
		{
			return t == 49;
		}
		return true;
	}

	private static Vector3 Anchor(Buildable b)
	{
		return b.transform.position + Vector3.up * ((b.Type == 48) ? ZipLine.AnchorHeight(48) : 1.4f);
	}

	private void SyncGridWires()
	{
		gnodes.Clear();
		foreach (Buildable item in Buildable.All)
		{
			if (item != null && !item.Building && !item.BeingMoved && IsNode(item.Type))
			{
				gnodes.Add(item);
			}
		}
		int count = gnodes.Count;
		gwant.Clear();
		gpair.Clear();
		if (count >= 2 && count <= 400)
		{
			bool[] array = new bool[count];
			float[] array2 = new float[count];
			int[] array3 = new int[count];
			for (int i = 0; i < count; i++)
			{
				array2[i] = float.MaxValue;
				array3[i] = -1;
			}
			for (int j = 0; j < count; j++)
			{
				if (array[j])
				{
					continue;
				}
				array2[j] = 0f;
				while (true)
				{
					int num = -1;
					float num2 = float.MaxValue;
					for (int k = 0; k < count; k++)
					{
						if (!array[k] && array2[k] < num2)
						{
							num2 = array2[k];
							num = k;
						}
					}
					if (num < 0 || num2 == float.MaxValue)
					{
						break;
					}
					array[num] = true;
					if (array3[num] >= 0)
					{
						long num3 = Key(gnodes[num], gnodes[array3[num]]);
						gwant.Add(num3);
						gpair[num3] = new Buildable[2]
						{
							gnodes[num],
							gnodes[array3[num]]
						};
					}
					Vector3 position = gnodes[num].transform.position;
					position.y = 0f;
					for (int l = 0; l < count; l++)
					{
						if (!array[l])
						{
							Vector3 position2 = gnodes[l].transform.position;
							position2.y = 0f;
							float magnitude = (position2 - position).magnitude;
							float num4 = Mathf.Max(PowerGrid.LinkRadiusOf(gnodes[num].Type), PowerGrid.LinkRadiusOf(gnodes[l].Type));
							if (magnitude <= num4 && magnitude < array2[l])
							{
								array2[l] = magnitude;
								array3[l] = num;
							}
						}
					}
				}
			}
			for (int m = 0; m < count; m++)
			{
				if (gnodes[m].Type != 49)
				{
					continue;
				}
				Vector3 position3 = gnodes[m].transform.position;
				position3.y = 0f;
				float num5 = PowerGrid.LinkRadiusOf(49);
				for (int n = 0; n < count; n++)
				{
					if (n == m)
					{
						continue;
					}
					Vector3 position4 = gnodes[n].transform.position;
					position4.y = 0f;
					if (!((position4 - position3).sqrMagnitude > num5 * num5))
					{
						long num6 = Key(gnodes[m], gnodes[n]);
						if (gwant.Add(num6))
						{
							gpair[num6] = new Buildable[2]
							{
								gnodes[m],
								gnodes[n]
							};
						}
					}
				}
			}
			List<long> list = new List<long>();
			foreach (long item2 in gwant)
			{
				Buildable[] array4 = gpair[item2];
				if (array4[0] == null || array4[1] == null || HasCable(array4[0], array4[1]))
				{
					list.Add(item2);
				}
			}
			foreach (long item3 in list)
			{
				gwant.Remove(item3);
			}
		}
		List<long> list2 = new List<long>();
		foreach (KeyValuePair<long, GameObject> gwire in gwires)
		{
			bool flag = false;
			if (gwant.Contains(gwire.Key) && gends.TryGetValue(gwire.Key, out var value) && gpair.TryGetValue(gwire.Key, out var value2))
			{
				flag = (Anchor(value2[0]) - value[0]).sqrMagnitude > 0.01f || (Anchor(value2[1]) - value[1]).sqrMagnitude > 0.01f;
			}
			if (!gwant.Contains(gwire.Key) || gwire.Value == null || flag)
			{
				list2.Add(gwire.Key);
			}
		}
		foreach (long item4 in list2)
		{
			if (gwires[item4] != null)
			{
				UnityEngine.Object.Destroy(gwires[item4]);
			}
			gwires.Remove(item4);
		}
		foreach (long item5 in gwant)
		{
			if (!gwires.ContainsKey(item5))
			{
				Buildable[] array5 = gpair[item5];
				if (!(array5[0] == null) && !(array5[1] == null))
				{
					gends[item5] = new Vector3[2]
					{
						Anchor(array5[0]),
						Anchor(array5[1])
					};
					gwires[item5] = MakeWire(gends[item5][0], gends[item5][1]);
				}
			}
		}
	}

	private long Key(Buildable a, Buildable b)
	{
		int num = a.GetInstanceID();
		int num2 = b.GetInstanceID();
		if (num > num2)
		{
			int num3 = num;
			num = num2;
			num2 = num3;
		}
		return ((long)num << 32) ^ (uint)num2;
	}

	private static bool HasCable(Buildable a, Buildable b)
	{
		foreach (ZipLine item in ZipLine.All)
		{
			if (!(item == null) && item.PowerSpan(out var a2, out var b2))
			{
				bool num = Near(a2, a) || Near(b2, a);
				bool flag = Near(a2, b) || Near(b2, b);
				if (num && flag)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool Near(Vector3 p, Buildable b)
	{
		Vector3 vector = b.transform.position - p;
		vector.y = 0f;
		return vector.sqrMagnitude <= 1f;
	}

	private static GameObject MakeWire(Vector3 from, Vector3 to)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
		gameObject.name = "GridWire";
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World, worldPositionStays: true);
		}
		Vector3 vector = to - from;
		float magnitude = vector.magnitude;
		gameObject.transform.position = (from + to) * 0.5f;
		if (magnitude > 0.001f)
		{
			gameObject.transform.up = vector / magnitude;
		}
		gameObject.transform.localScale = new Vector3(0.045f, Mathf.Max(0.05f, magnitude * 0.5f), 0.045f);
		GameBootstrap.SetColor(gameObject, new Color(0.42f, 0.26f, 0.13f));
		Renderer component = gameObject.GetComponent<Renderer>();
		if (component != null)
		{
			component.shadowCastingMode = ShadowCastingMode.Off;
		}
		return gameObject;
	}

	private void Tick()
	{
		if (Time.time >= nextGrid)
		{
			nextGrid = Time.time + 1f;
			if (GameBootstrap.World != null)
			{
				SyncGridWires();
			}
			else
			{
				foreach (KeyValuePair<long, GameObject> gwire in gwires)
				{
					if (gwire.Value != null)
					{
						UnityEngine.Object.Destroy(gwire.Value);
					}
				}
				gwires.Clear();
			}
		}
		seen.Clear();
		if (BuildModeNow && PowerConsumer.Enabled && PowerConsumer.PowerSource != null && PowerGrid.Active)
		{
			foreach (Buildable item in Buildable.All)
			{
				if (!(item == null) && !item.Building && !item.BeingMoved && !item.IsPuppet)
				{
					PowerConsumer component = item.GetComponent<PowerConsumer>();
					if (!(component == null) && component.ActiveDraw > 0)
					{
						seen.Add(item);
						Sync(item, component);
					}
				}
			}
		}
		gone.Clear();
		foreach (KeyValuePair<Buildable, Link> link in links)
		{
			if (link.Key == null || !seen.Contains(link.Key))
			{
				gone.Add(link.Key);
			}
		}
		foreach (Buildable item2 in gone)
		{
			Clear(links[item2]);
			links.Remove(item2);
		}
	}

	private void Sync(Buildable b, PowerConsumer pc)
	{
		if (!links.TryGetValue(b, out var value))
		{
			value = new Link();
			links[b] = value;
		}
		Buildable buildable = PowerGrid.FeederAt(b.transform.position);
		int num = ((!(buildable == null)) ? ((!PowerGrid.IsPowered(b)) ? 1 : 2) : 0);
		Vector3 vector = b.transform.position + Vector3.up * 1.4f;
		Vector3 vector2 = ((buildable == null) ? vector : (buildable.transform.position + Vector3.up * ((buildable.Type == 48) ? ZipLine.AnchorHeight(48) : 1.4f)));
		if (value.Feeder == buildable && value.State == num && (value.To - vector).sqrMagnitude < 0.01f && (value.From - vector2).sqrMagnitude < 0.01f && value.Lamp != null)
		{
			return;
		}
		Clear(value);
		value.Feeder = buildable;
		value.State = num;
		value.From = vector2;
		value.To = vector;
		bool flag = buildable is ZipLine zipLine && zipLine.CableEndsNear(vector, 0.6f);
		if (buildable != null && !flag && (vector2 - vector).sqrMagnitude > 0.04f)
		{
			GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			FieldScene.Changed(obj);
			GameObject gameObject = obj;
			UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
			gameObject.name = "PowerLinkWire";
			if (GameBootstrap.World != null)
			{
				gameObject.transform.SetParent(GameBootstrap.World, worldPositionStays: true);
			}
			Vector3 vector3 = vector - vector2;
			float magnitude = vector3.magnitude;
			gameObject.transform.position = (vector2 + vector) * 0.5f;
			gameObject.transform.up = vector3 / magnitude;
			gameObject.transform.localScale = new Vector3(0.035f, magnitude * 0.5f, 0.035f);
			GameBootstrap.SetColor(gameObject, (num == 2) ? On : Off);
			value.Wire = gameObject;
		}
		GameObject obj2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(obj2);
		GameObject gameObject2 = obj2;
		UnityEngine.Object.Destroy(gameObject2.GetComponent<Collider>());
		gameObject2.name = "PowerLinkLamp";
		if (GameBootstrap.World != null)
		{
			gameObject2.transform.SetParent(GameBootstrap.World, worldPositionStays: true);
		}
		gameObject2.transform.position = vector;
		gameObject2.transform.localScale = Vector3.one * 0.22f;
		Renderer component = gameObject2.GetComponent<Renderer>();
		if (lampMat == null)
		{
			lampMat = new Material(GameBootstrap.LineShader());
		}
		component.sharedMaterial = lampMat;
		MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
		Color value2 = ((num == 2) ? OnLamp : Off);
		materialPropertyBlock.SetColor("_BaseColor", value2);
		materialPropertyBlock.SetColor("_Color", value2);
		component.SetPropertyBlock(materialPropertyBlock);
		component.shadowCastingMode = ShadowCastingMode.Off;
		value.Lamp = gameObject2;
	}

	private static void Clear(Link l)
	{
		if (l.Wire != null)
		{
			UnityEngine.Object.Destroy(l.Wire);
		}
		if (l.Lamp != null)
		{
			UnityEngine.Object.Destroy(l.Lamp);
		}
		l.Wire = null;
		l.Lamp = null;
	}

	public static void SetBuildCursor(int type, bool show, Vector3 pos)
	{
		cursorType = type;
		cursorShow = show;
		cursorPos = pos;
		cursorFrame = Time.frameCount;
	}

	private void LateUpdate()
	{
		used = 0;
		try
		{
			DrawBuildRings();
		}
		catch
		{
		}
		for (int i = used; i < pool.Count; i++)
		{
			if (pool[i] != null && pool[i].enabled)
			{
				pool[i].enabled = false;
			}
		}
	}

	private void DrawBuildRings()
	{
		if (cursorType < 0 || Time.frameCount - cursorFrame > 1)
		{
			return;
		}
		bool flag = cursorType == 47 || cursorType == 48 || cursorType == 49;
		bool flag2 = PowerConsumer.DrawOf(cursorType) > 0;
		if (!flag && !flag2)
		{
			return;
		}
		foreach (Buildable item in Buildable.All)
		{
			if (!(item == null) && !item.Building && !item.IsPuppet)
			{
				float num = PowerGrid.RadiusOf(item.Type);
				if (num > 0f)
				{
					Ring(item.transform.position, num, CoverC, 0.08f);
				}
			}
		}
		if (!cursorShow)
		{
			return;
		}
		if (flag)
		{
			float num2 = PowerGrid.RadiusOf(cursorType);
			float num3 = PowerGrid.LinkRadiusOf(cursorType);
			if (num2 > 0f)
			{
				Ring(cursorPos, num2, FeedC, 0.14f);
			}
			if (num3 > 0f)
			{
				Ring(cursorPos, num3, LinkC, 0.1f);
			}
			Vector3 a = cursorPos + Vector3.up * 1.5f;
			{
				foreach (Buildable item2 in Buildable.All)
				{
					if (item2 == null || item2.Building || item2.IsPuppet)
					{
						continue;
					}
					float num4 = PowerGrid.LinkRadiusOf(item2.Type);
					if (!(num4 <= 0f))
					{
						float num5 = Mathf.Max(num3, num4);
						Vector3 vector = item2.transform.position - cursorPos;
						vector.y = 0f;
						if (!(vector.sqrMagnitude < 0.25f) && !(vector.sqrMagnitude > num5 * num5))
						{
							Line(a, item2.transform.position + Vector3.up * 1.5f, LinkC, 0.09f);
						}
					}
				}
				return;
			}
		}
		Buildable buildable = PowerGrid.FeederAt(cursorPos);
		if (buildable != null)
		{
			Line(cursorPos + Vector3.up * 1.4f, buildable.transform.position + Vector3.up * ((buildable.Type == 48) ? ZipLine.AnchorHeight(48) : 1.4f), FeedC, 0.08f);
		}
		else
		{
			Ring(cursorPos, 1.6f, Off, 0.12f);
		}
	}

	private LineRenderer Next(Color c, float w)
	{
		LineRenderer lineRenderer;
		if (used < pool.Count && pool[used] != null)
		{
			lineRenderer = pool[used];
		}
		else
		{
			GameObject obj = new GameObject("PowerRing");
			UnityEngine.Object.DontDestroyOnLoad(obj);
			lineRenderer = obj.AddComponent<LineRenderer>();
			lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
			lineRenderer.receiveShadows = false;
			lineRenderer.useWorldSpace = true;
			if (used < pool.Count)
			{
				pool[used] = lineRenderer;
			}
			else
			{
				pool.Add(lineRenderer);
			}
		}
		used++;
		if (!mats.TryGetValue(c, out var value))
		{
			value = new Material(GameBootstrap.LineShader());
			if (value.HasProperty("_BaseColor"))
			{
				value.SetColor("_BaseColor", c);
			}
			if (value.HasProperty("_Color"))
			{
				value.SetColor("_Color", c);
			}
			value.color = c;
			mats[c] = value;
		}
		lineRenderer.sharedMaterial = value;
		LineRenderer lineRenderer2 = lineRenderer;
		Color startColor = (lineRenderer.endColor = c);
		lineRenderer2.startColor = startColor;
		LineRenderer lineRenderer3 = lineRenderer;
		float startWidth = (lineRenderer.endWidth = w);
		lineRenderer3.startWidth = startWidth;
		lineRenderer.enabled = true;
		return lineRenderer;
	}

	private void Ring(Vector3 c, float r, Color col, float w)
	{
		LineRenderer lineRenderer = Next(col, w);
		lineRenderer.loop = true;
		lineRenderer.positionCount = 72;
		for (int i = 0; i < 72; i++)
		{
			float f = (float)i * MathF.PI * 2f / 72f;
			float x = c.x + Mathf.Cos(f) * r;
			float z = c.z + Mathf.Sin(f) * r;
			float y = Mathf.Max(GameBootstrap.Hill(x, z), c.y - 0.5f) + 0.25f;
			lineRenderer.SetPosition(i, new Vector3(x, y, z));
		}
	}

	private void Line(Vector3 a, Vector3 b, Color col, float w)
	{
		LineRenderer lineRenderer = Next(col, w);
		lineRenderer.loop = false;
		lineRenderer.positionCount = 2;
		lineRenderer.SetPosition(0, a);
		lineRenderer.SetPosition(1, b);
	}
}
