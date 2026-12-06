using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class WorldCuller : MonoBehaviour
{
	private class Entry
	{
		public Renderer[] rends;

		public Collider[] cols;

		public Transform visual;

		public bool drawn = true;

		public bool solid = true;

		public bool shadow = true;

		public Renderer[] linii = Array.Empty<Renderer>();

		public bool liniiSkryty;

		public Vector4 pyatno;

		public bool bokSkryt;

		public float height;

		public int zaslonPodryad;

		public bool zaslonen;

		public float nextRecache;

		public GameObject impostor;

		public bool triedImpostor;
	}

	private class ZSost
	{
		public Renderer[] rends;

		public bool vidno = true;

		public bool ten = true;
	}

	public const int ZombieLayer = 20;

	public const int KullingSloy = 21;

	private static int _kullingMaska;

	private const float ShadowOff = -0.3f;

	private const float ShadowOn = -0.05f;

	private const float SpinaOff = -0.2f;

	private const float SpinaOn = -0.05f;

	private const float SpinaRyadom = 18f;

	private const bool ZaslonVklyuchen = true;

	private const int ZaslonLuchejZaTakt = 800;

	private int zaslonLuchej;

	private const float ZaslonOtKogo = 3f;

	private const float ZaslonOtKuda = 9f;

	private const float ZaslonKletka = 4f;

	private const int ZaslonTaktov = 2;

	private const float ShadowKeepNear = 25f;

	private const float ZombieNear = 14f;

	private const float PlayerNear = 45f;

	private const float Cell = 16f;

	private readonly Dictionary<Buildable, Entry> map = new Dictionary<Buildable, Entry>();

	private readonly List<Buildable> dead = new List<Buildable>();

	public readonly List<Buildable> lodMiddle = new List<Buildable>();

	private readonly List<Buildable> lodDistant = new List<Buildable>();

	private readonly Dictionary<long, int> zcells = new Dictionary<long, int>();

	private readonly HashSet<long> steny = new HashSet<long>();

	private readonly Dictionary<Zombie, ZSost> zsost = new Dictionary<Zombie, ZSost>();

	private readonly List<Zombie> zmertvye = new List<Zombie>();

	private float next;

	private float samoDt = 0.25f;

	private int recacheBudget;

	public static int SchetRisuem;

	public static int SchetSzadi;

	public static int SchetDalyu;

	public static int SchetVsego;

	public static int SchetZaslon;

	public static int SchetBok;

	private static bool _nadoVernut;

	public static bool ZamorozhenVzglyad;

	public static Vector3 ZamerCp;

	public static Vector3 ZamerCf = Vector3.forward;

	private const float VzglyadSdvig = 1.2f;

	private const float VzglyadPovorot = 0.985f;

	private Vector3 bylCp;

	private Vector3 bylCf = Vector3.forward;

	public static float FullModelDistance => 65f;

	private static float DrawOff => FullModelDistance;

	private static float DrawOn => FullModelDistance;

	private static float BlurryDistance => 235f * Mathf.Sqrt(Mathf.Clamp(EngineerGraphics.Lod, 0.5f, 4f));

	private static float BokOff => CullingSettings.Cosine;

	private static float BokOn => CullingSettings.ReturnCosine;

	private static float ZombiDaleko => CullingSettings.Radius;

	private static float ZombiBlizko => Mathf.Max(1f, CullingSettings.Radius - 3f);

	private static float ZombiSzadi => BokOff;

	private static float ZombiSpereedi => BokOn;

	public static float PorogSzadi => -0.2f;

	public static bool Vyklyuchen
	{
		get
		{
			return PlayerPrefs.GetInt("kulling_off") == 1;
		}
		set
		{
			PlayerPrefs.SetInt("kulling_off", value ? 1 : 0);
			_nadoVernut = true;
		}
	}

	public static void SetLayerRecursive(GameObject go, int layer)
	{
		go.layer = layer;
		foreach (Transform item in go.transform)
		{
			SetLayerRecursive(item.gameObject, layer);
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Spawn()
	{
		Physics.IgnoreLayerCollision(20, 20, ignore: true);
		for (int i = 0; i < 32; i++)
		{
			Physics.IgnoreLayerCollision(21, i, ignore: true);
		}
		_kullingMaska = 2097152;
		GameObject obj = new GameObject("WorldCuller");
		obj.AddComponent<WorldCuller>();
		UnityEngine.Object.DontDestroyOnLoad(obj);
	}

	private static bool Walkable(int t)
	{
		return true;
	}

	private static long Key(int x, int z)
	{
		return ((long)x << 32) ^ (uint)z;
	}

	private void Update()
	{
		if (FieldLoad.Active)
		{
			return;
		}
		if (Vyklyuchen)
		{
			if (_nadoVernut)
			{
				_nadoVernut = false;
				VernutVsyo();
			}
			return;
		}
		if (_nadoVernut)
		{
			_nadoVernut = false;
		}
		long t = HitchProbe.T();
		UgolKadr();
		UpdateBody();
		HitchProbe.Add("куллер", t);
	}

	private void VernutVsyo()
	{
		foreach (KeyValuePair<Buildable, Entry> item in map)
		{
			Entry value = item.Value;
			if (value == null)
			{
				continue;
			}
			value.drawn = true;
			value.bokSkryt = false;
			value.zaslonen = false;
			value.liniiSkryty = false;
			value.shadow = true;
			value.solid = true;
			if (value.cols != null)
			{
				Collider[] cols = value.cols;
				foreach (Collider collider in cols)
				{
					if (collider != null)
					{
						collider.enabled = true;
					}
				}
			}
			Renderer[] rends;
			if (value.rends != null)
			{
				rends = value.rends;
				foreach (Renderer renderer in rends)
				{
					if (renderer != null)
					{
						renderer.shadowCastingMode = ShadowCastingMode.On;
					}
				}
			}
			if (value.rends != null)
			{
				rends = value.rends;
				foreach (Renderer renderer2 in rends)
				{
					if (renderer2 != null)
					{
						renderer2.enabled = true;
					}
				}
			}
			if (value.linii == null)
			{
				continue;
			}
			rends = value.linii;
			foreach (Renderer renderer3 in rends)
			{
				if (renderer3 != null)
				{
					renderer3.enabled = true;
				}
			}
		}
		foreach (ZSost value2 in zsost.Values)
		{
			value2.vidno = true;
			value2.ten = true;
			Renderer[] rends = value2.rends;
			foreach (Renderer renderer4 in rends)
			{
				if (renderer4 != null)
				{
					renderer4.enabled = true;
					renderer4.shadowCastingMode = ShadowCastingMode.On;
				}
			}
		}
		LodSpriteClusters.Clear();
		Debug.Log("КУЛЛЕР ВЫКЛЮЧЕН: всё возвращено на экран");
	}

	public static bool VidnoIgroku(Vector3 pos)
	{
		if (Vyklyuchen)
		{
			return true;
		}
		Camera main = Camera.main;
		if (main == null)
		{
			return true;
		}
		Vector3 vector = (ZamorozhenVzglyad ? ZamerCp : main.transform.position);
		Vector3 lhs = (ZamorozhenVzglyad ? ZamerCf : main.transform.forward);
		Vector3 vector2 = pos - vector;
		if (!CullingSettings.InRange(vector, pos))
		{
			return false;
		}
		if (vector2.sqrMagnitude < 0.0001f)
		{
			return true;
		}
		return Vector3.Dot(lhs, vector2.normalized) >= BokOff;
	}

	private static bool SkvoznoyTip(int t)
	{
		return true;
	}

	private bool VzglyadDvinulsya(Vector3 cp, Vector3 cf)
	{
		if ((cp - bylCp).sqrMagnitude > 1.44f)
		{
			return true;
		}
		return Vector3.Dot(cf, bylCf) < 0.985f;
	}

	private void UgolKadr()
	{
		Camera main = Camera.main;
		if (main == null)
		{
			return;
		}
		Vector3 vector = (ZamorozhenVzglyad ? ZamerCp : main.transform.position);
		Vector3 vector2 = (ZamorozhenVzglyad ? ZamerCf : main.transform.forward);
		if (VzglyadDvinulsya(vector, vector2))
		{
			next = 0f;
		}
		SchetBok = 0;
		foreach (KeyValuePair<Buildable, Entry> item in map)
		{
			Buildable key = item.Key;
			Entry value = item.Value;
			if (key == null || value.rends.Length == 0)
			{
				continue;
			}
			Vector3 vector3 = key.transform.position - vector;
			float sqrMagnitude = vector3.sqrMagnitude;
			bool flag = false;
			if (sqrMagnitude >= 0.0001f)
			{
				float num = FieldGeometry.Visible(vector2, vector3.normalized, key);
				flag = (value.bokSkryt ? (num < BokOn) : (num < BokOff));
			}
			if (flag)
			{
				SchetBok++;
			}
			if (flag == value.bokSkryt)
			{
				continue;
			}
			value.bokSkryt = flag;
			Renderer[] rends = value.rends;
			foreach (Renderer renderer in rends)
			{
				if (renderer != null)
				{
					renderer.enabled = value.drawn && !flag;
				}
			}
			rends = value.linii;
			foreach (Renderer renderer2 in rends)
			{
				if (renderer2 != null)
				{
					renderer2.enabled = value.drawn && !flag && !value.liniiSkryty;
				}
			}
			if (value.impostor != null)
			{
				value.impostor.SetActive(!flag && !value.drawn && !value.zaslonen);
			}
		}
	}

	public void UpdateBody()
	{
		if (Time.time < next)
		{
			return;
		}
		float num = ((next > 0f) ? Mathf.Min(Time.time - (next - 0.25f), 2f) : 0.25f);
		next = Time.time + 0.25f;
		samoDt = num;
		if (GameBootstrap.World == null)
		{
			map.Clear();
			return;
		}
		try
		{
			Tick();
		}
		catch
		{
		}
	}

	private void Tick()
	{
		//Discarded unreachable code: IL_0126
		Camera main = Camera.main;
		Vector3 vector = ((main != null) ? main.transform.position : Vector3.zero);
		Vector3 vector2 = ((main != null) ? main.transform.forward : Vector3.forward);
		if (ZamorozhenVzglyad)
		{
			vector = ZamerCp;
			vector2 = ZamerCf;
		}
		zcells.Clear();
		foreach (Zombie item in Zombie.All)
		{
			if (!(item == null))
			{
				Vector3 position = item.transform.position;
				long key = Key(Mathf.FloorToInt(position.x / 16f), Mathf.FloorToInt(position.z / 16f));
				zcells.TryGetValue(key, out var value);
				zcells[key] = value + 1;
			}
		}
		Impostors.Budget = 1;
		recacheBudget = 20;
		PlayerController me = PlayerController.Me;
		SchetRisuem = 0;
		SchetSzadi = 0;
		SchetDalyu = 0;
		SchetVsego = 0;
		SchetZaslon = 0;
		bylCp = vector;
		bylCf = vector2;
		zaslonLuchej = 0;
		Vector3 vector3 = ((me != null) ? me.transform.position : vector);
		lodMiddle.Clear();
		lodDistant.Clear();
		foreach (Buildable item2 in Buildable.All)
		{
			if (item2 == null)
			{
				continue;
			}
			if (!map.TryGetValue(item2, out var value2))
			{
				value2 = new Entry();
				map[item2] = value2;
				Recache(item2, value2);
			}
			item2.SamoRemont(samoDt);
			bool flag = value2.rends.Length != 0 && value2.rends[0] == null;
			if (flag || (Time.time >= value2.nextRecache && recacheBudget > 0))
			{
				Recache(item2, value2);
				if (!flag)
				{
					recacheBudget--;
				}
			}
			Vector3 position2 = item2.transform.position;
			Vector3 vector4 = position2 - vector;
			float sqrMagnitude = vector4.sqrMagnitude;
			if (sqrMagnitude >= 0.0001f)
			{
				float num = FieldGeometry.Visible(vector2, vector4.normalized, item2);
				value2.bokSkryt = (value2.bokSkryt ? (num < BokOn) : (num < BokOff));
			}
			else
			{
				value2.bokSkryt = false;
			}
			bool flag2 = sqrMagnitude <= CullingSettings.Radius * CullingSettings.Radius && !value2.bokSkryt && (item2.Type == 54 || (value2.drawn ? (sqrMagnitude < DrawOff * DrawOff) : (sqrMagnitude < DrawOn * DrawOn)));
			if (flag2)
			{
			}
			value2.zaslonPodryad = 0;
			value2.zaslonen = false;
			bool bokSkryt = value2.bokSkryt;
			bool flag3 = !flag2;
			if (flag3 != value2.liniiSkryty && value2.linii.Length != 0)
			{
				value2.liniiSkryty = flag3;
				Renderer[] linii = value2.linii;
				foreach (Renderer renderer in linii)
				{
					if (renderer != null)
					{
						renderer.enabled = !flag3;
					}
				}
			}
			SchetVsego++;
			if (flag2)
			{
				SchetRisuem++;
			}
			else if (bokSkryt)
			{
				SchetSzadi++;
			}
			else if (value2.zaslonen)
			{
				SchetZaslon++;
			}
			else
			{
				SchetDalyu++;
			}
			if (flag2 != value2.drawn)
			{
				value2.drawn = flag2;
				bool flag4 = flag2 && !value2.bokSkryt;
				Renderer[] linii = value2.rends;
				foreach (Renderer renderer2 in linii)
				{
					if (renderer2 != null)
					{
						renderer2.enabled = flag4;
					}
				}
				if (value2.impostor != null)
				{
					value2.impostor.SetActive(!flag2 && !value2.bokSkryt && !value2.zaslonen);
				}
			}
			if (value2.rends.Length != 0)
			{
				Vector3 vector5 = position2 - vector;
				bool flag5;
				if (vector5.sqrMagnitude < 625f)
				{
					flag5 = true;
				}
				else
				{
					float num2 = Vector3.Dot(vector2, vector5.normalized);
					flag5 = (value2.shadow ? (num2 > -0.3f) : (num2 > -0.05f));
				}
				if (flag5 != value2.shadow)
				{
					value2.shadow = flag5;
					ShadowCastingMode shadowCastingMode = (flag5 ? ShadowCastingMode.On : ShadowCastingMode.Off);
					Renderer[] linii = value2.rends;
					foreach (Renderer renderer3 in linii)
					{
						if (renderer3 != null)
						{
							renderer3.shadowCastingMode = shadowCastingMode;
						}
					}
				}
			}
			if (value2.impostor != null)
			{
				UnityEngine.Object.Destroy(value2.impostor);
				value2.impostor = null;
			}
			if (sqrMagnitude <= CullingSettings.Radius * CullingSettings.Radius && !value2.drawn && !value2.zaslonen && !value2.bokSkryt && !item2.Building)
			{
				if (sqrMagnitude <= BlurryDistance * BlurryDistance)
				{
					lodMiddle.Add(item2);
				}
				else
				{
					lodDistant.Add(item2);
				}
			}
			if (value2.cols.Length == 0)
			{
				continue;
			}
			bool flag6 = item2.Building || item2.BeingMoved || Walkable(item2.Type) || (position2 - vector3).sqrMagnitude < 2025f || ZombieAround(position2);
			if (flag6 == value2.solid)
			{
				continue;
			}
			value2.solid = flag6;
			Collider[] cols = value2.cols;
			foreach (Collider collider in cols)
			{
				if (collider != null)
				{
					collider.enabled = flag6;
				}
			}
		}
		FieldSpriteClusters.Update(main, lodMiddle, lodDistant);
		foreach (Zombie item3 in Zombie.All)
		{
			if (item3 == null)
			{
				continue;
			}
			Renderer[] linii;
			if (!zsost.TryGetValue(item3, out var value3))
			{
				value3 = new ZSost();
				List<Renderer> list = new List<Renderer>();
				linii = item3.GetComponentsInChildren<Renderer>(includeInactive: true);
				foreach (Renderer renderer4 in linii)
				{
					if (renderer4 != null && !(renderer4 is ParticleSystemRenderer) && !(renderer4 is LineRenderer))
					{
						list.Add(renderer4);
					}
				}
				value3.rends = list.ToArray();
				zsost[item3] = value3;
			}
			if (value3.rends.Length == 0)
			{
				continue;
			}
			Vector3 vector6 = item3.transform.position - vector;
			float sqrMagnitude2 = vector6.sqrMagnitude;
			bool flag7 = (value3.vidno ? (sqrMagnitude2 < ZombiDaleko * ZombiDaleko) : (sqrMagnitude2 < ZombiBlizko * ZombiBlizko));
			if (sqrMagnitude2 >= 0.0001f)
			{
				float num3 = Vector3.Dot(vector2, vector6.normalized);
				if (flag7 && !(value3.vidno ? (num3 >= ZombiSzadi) : (num3 >= ZombiSpereedi)))
				{
					flag7 = false;
				}
			}
			bool flag8 = flag7;
			if (flag7 != value3.vidno)
			{
				value3.vidno = flag7;
				linii = value3.rends;
				foreach (Renderer renderer5 in linii)
				{
					if (renderer5 != null)
					{
						renderer5.enabled = flag7;
					}
				}
			}
			if (flag8 == value3.ten)
			{
				continue;
			}
			value3.ten = flag8;
			ShadowCastingMode shadowCastingMode2 = (flag8 ? ShadowCastingMode.On : ShadowCastingMode.Off);
			linii = value3.rends;
			foreach (Renderer renderer6 in linii)
			{
				if (renderer6 != null)
				{
					renderer6.shadowCastingMode = shadowCastingMode2;
				}
			}
		}
		zmertvye.Clear();
		foreach (KeyValuePair<Zombie, ZSost> item4 in zsost)
		{
			if (item4.Key == null)
			{
				zmertvye.Add(item4.Key);
			}
		}
		foreach (Zombie item5 in zmertvye)
		{
			zsost.Remove(item5);
		}
		dead.Clear();
		foreach (KeyValuePair<Buildable, Entry> item6 in map)
		{
			if (item6.Key == null)
			{
				dead.Add(item6.Key);
				if (item6.Value.impostor != null)
				{
					UnityEngine.Object.Destroy(item6.Value.impostor);
				}
			}
		}
		foreach (Buildable item7 in dead)
		{
			map.Remove(item7);
		}
	}

	private bool ZombieAround(Vector3 p)
	{
		int num = Mathf.CeilToInt(0.875f);
		int num2 = Mathf.FloorToInt(p.x / 16f);
		int num3 = Mathf.FloorToInt(p.z / 16f);
		for (int i = -num; i <= num; i++)
		{
			for (int j = -num; j <= num; j++)
			{
				if (zcells.ContainsKey(Key(num2 + i, num3 + j)))
				{
					return true;
				}
			}
		}
		return false;
	}

	private bool TochnoZaslonena(Vector3 cp, Vector3 bp, float vysota, Vector4 pyatno)
	{
		float num = Mathf.Max(vysota, 1f);
		float num2 = pyatno.x;
		float num3 = pyatno.y;
		float num4 = pyatno.z;
		float num5 = pyatno.w;
		if (!(num4 > num2) && !(num5 > num3))
		{
			num2 = (num4 = bp.x);
			num3 = (num5 = bp.z);
		}
		if (!LuchZakryt(cp, bp))
		{
			return false;
		}
		if (!LuchZakryt(cp, new Vector3((num2 + num4) * 0.5f, bp.y + num * 0.95f, (num3 + num5) * 0.5f)))
		{
			return false;
		}
		for (int i = 0; i < 8; i++)
		{
			float f = (float)i / 8f * 2f * MathF.PI;
			float x = Mathf.Lerp(num2, num4, 0.5f + 0.5f * Mathf.Cos(f));
			float z = Mathf.Lerp(num3, num5, 0.5f + 0.5f * Mathf.Sin(f));
			if (!LuchZakryt(cp, new Vector3(x, bp.y + num * 0.25f, z)))
			{
				return false;
			}
			if (!LuchZakryt(cp, new Vector3(x, bp.y + num * 0.6f, z)))
			{
				return false;
			}
			if (!LuchZakryt(cp, new Vector3(x, bp.y + num * 0.95f, z)))
			{
				return false;
			}
		}
		return true;
	}

	private bool LuchZakryt(Vector3 cp, Vector3 tochka)
	{
		Vector3 vector = tochka - cp;
		float num = vector.magnitude - 3f;
		if (num <= 1f)
		{
			return false;
		}
		return Physics.Raycast(cp, vector.normalized, num, _kullingMaska, QueryTriggerInteraction.Ignore);
	}

	private bool Zaslonena(Vector3 ot, Vector3 do_)
	{
		int num = Mathf.FloorToInt(ot.x / 4f);
		int num2 = Mathf.FloorToInt(ot.z / 4f);
		int num3 = Mathf.FloorToInt(do_.x / 4f);
		int num4 = Mathf.FloorToInt(do_.z / 4f);
		int num5 = Mathf.Abs(num3 - num);
		int num6 = Mathf.Abs(num4 - num2);
		int num7 = ((num < num3) ? 1 : (-1));
		int num8 = ((num2 < num4) ? 1 : (-1));
		int num9 = num5 - num6;
		int num10 = 0;
		int num11 = num5 + num6;
		int num12 = num;
		int num13 = num2;
		while (num10++ < num11)
		{
			int num14 = num9 * 2;
			if (num14 > -num6)
			{
				num9 -= num6;
				num12 += num7;
			}
			if (num14 < num5)
			{
				num9 += num5;
				num13 += num8;
			}
			if (num12 == num3 && num13 == num4)
			{
				break;
			}
			if (num10 > 1 && steny.Contains(Key(num12, num13)))
			{
				return true;
			}
		}
		return false;
	}

	private void Recache(Buildable b, Entry e)
	{
		e.nextRecache = Time.time + 15f + UnityEngine.Random.value * 15f;
		List<Renderer> list = new List<Renderer>();
		Renderer[] componentsInChildren = b.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (!(renderer == null) && !(renderer is ParticleSystemRenderer) && !(renderer is LineRenderer) && !(renderer.name == "Coil") && !(renderer.name == "Beam") && !(renderer.GetComponent<TextMesh>() != null))
			{
				list.Add(renderer);
				if (!e.drawn)
				{
					renderer.enabled = false;
				}
			}
		}
		List<Renderer> list2 = new List<Renderer>();
		LineRenderer[] componentsInChildren2 = b.GetComponentsInChildren<LineRenderer>(includeInactive: true);
		foreach (LineRenderer lineRenderer in componentsInChildren2)
		{
			if (lineRenderer != null && lineRenderer.name != "Beam" && lineRenderer.name != "Coil")
			{
				list2.Add(lineRenderer);
			}
		}
		e.linii = list2.ToArray();
		e.rends = list.ToArray();
		float num = 0f;
		float x = b.transform.position.x;
		float num2 = x;
		float z = b.transform.position.z;
		float num3 = z;
		componentsInChildren = e.rends;
		foreach (Renderer renderer2 in componentsInChildren)
		{
			if (!(renderer2 == null))
			{
				num = Mathf.Max(num, renderer2.bounds.max.y - b.transform.position.y);
				Bounds bounds = renderer2.bounds;
				if (bounds.min.x < x)
				{
					x = bounds.min.x;
				}
				if (bounds.max.x > num2)
				{
					num2 = bounds.max.x;
				}
				if (bounds.min.z < z)
				{
					z = bounds.min.z;
				}
				if (bounds.max.z > num3)
				{
					num3 = bounds.max.z;
				}
			}
		}
		e.height = num;
		e.pyatno = new Vector4(x, z, num2, num3);
		float num4 = Mathf.Max(num2 - x, num3 - z);
		float num5 = Mathf.Max(0f, num2 - x) * Mathf.Max(0f, num3 - z);
		bool flag = num4 >= 2f && num5 >= 1.2f;
		if (e.rends.Length != 0 && num >= 3f && flag && !SkvoznoyTip(b.Type))
		{
			Transform transform = b.transform.Find("КулингКоробка");
			GameObject gameObject;
			if (transform == null)
			{
				gameObject = new GameObject("КулингКоробка");
				gameObject.layer = 21;
				gameObject.transform.SetParent(b.transform, worldPositionStays: false);
				gameObject.AddComponent<BoxCollider>();
			}
			else
			{
				gameObject = transform.gameObject;
			}
			BoxCollider component = gameObject.GetComponent<BoxCollider>();
			if (component != null)
			{
				gameObject.transform.rotation = Quaternion.identity;
				Vector3 position = new Vector3((x + num2) * 0.5f, b.transform.position.y + num * 0.5f, (z + num3) * 0.5f);
				gameObject.transform.position = position;
				component.center = Vector3.zero;
				component.size = new Vector3(Mathf.Max(0.2f, num2 - x), Mathf.Max(0.2f, num), Mathf.Max(0.2f, num3 - z));
			}
		}
		else
		{
			Transform transform2 = b.transform.Find("КулингКоробка");
			if (transform2 != null)
			{
				UnityEngine.Object.Destroy(transform2.gameObject);
			}
		}
		List<Collider> list3 = new List<Collider>();
		Collider[] componentsInChildren3 = b.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren3)
		{
			if (!(collider == null) && !collider.isTrigger)
			{
				list3.Add(collider);
				if (!e.solid)
				{
					collider.enabled = false;
				}
			}
		}
		e.cols = list3.ToArray();
	}

	public void PrimeBuilding(Buildable building)
	{
		if (!map.TryGetValue(building, out var value))
		{
			value = new Entry();
			map[building] = value;
		}
		Recache(building, value);
	}
}
