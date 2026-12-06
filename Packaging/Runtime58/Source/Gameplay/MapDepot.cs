using System.Collections.Generic;
using UnityEngine;

public class MapDepot : MonoBehaviour
{
	public struct SaveState
	{
		public bool opened;

		public float stock;
	}

	public static readonly List<MapDepot> All = new List<MapDepot>();

	public static readonly List<SaveState> Pending = new List<SaveState>();

	public const float Zone = 7f;

	public const float OpenTime = 3f;

	private const float FlowRate = 500f;

	public const float OilFull = 1500f;

	public const float MetalFull = 2500f;

	private PlayerController player;

	private const float FillRate = 60f;

	private float nextScan;

	private readonly List<IMetalSource> metalSrc = new List<IMetalSource>();

	private readonly List<IOilSource> oilSrc = new List<IOilSource>();

	private Transform orb;

	private float flowAcc;

	private float phase;

	private float zcap;

	private bool zombieHeld;

	public bool IsOil { get; private set; }

	public bool Opened { get; private set; }

	public float Open { get; private set; }

	public float Stock { get; private set; }

	public float Full
	{
		get
		{
			if (!IsOil)
			{
				return 2500f;
			}
			return 1500f;
		}
	}

	public float Cap
	{
		get
		{
			if (!IsOil)
			{
				return 3000f;
			}
			return 8000f;
		}
	}

	public int NearZombies { get; private set; }

	public bool Fed { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRegistry()
	{
		All.Clear();
		Pending.Clear();
	}

	private void OnEnable()
	{
		if (!All.Contains(this))
		{
			All.Add(this);
		}
	}

	private void OnDisable()
	{
		All.Remove(this);
	}

	public static void SpawnAll()
	{
		int num = 0;
		foreach (KeyValuePair<int, Vector3> item in MapSites.All())
		{
			if (item.Key != 2 && item.Key != 3)
			{
				continue;
			}
			MapDepot mapDepot = Create(item.Value, item.Key == 2);
			if (num < Pending.Count)
			{
				mapDepot.Opened = Pending[num].opened;
				mapDepot.Stock = Mathf.Clamp(Pending[num].stock, 0f, mapDepot.Cap);
				if (mapDepot.Opened)
				{
					mapDepot.Open = 3f;
				}
			}
			num++;
		}
		Pending.Clear();
	}

	public static MapDepot Create(Vector3 groundPos, bool oil)
	{
		GameObject gameObject = new GameObject(oil ? "MapOilDepot" : "MapMetalDepot");
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = groundPos;
		MapDepot mapDepot = gameObject.AddComponent<MapDepot>();
		mapDepot.IsOil = oil;
		mapDepot.Stock = mapDepot.Full;
		GameObject gameObject2 = (oil ? MetalStorage.BuildOilModel(1) : MetalStorage.BuildMetalModel(1));
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		if (!oil)
		{
			gameObject2.transform.localScale = Vector3.one * 1.8f;
		}
		MetalStorage.P(PrimitiveType.Cube, gameObject.transform, new Vector3(2.8f, 0.05f, -2.2f), new Vector3(2.4f, 0.1f, 1.6f), new Color(0.3f, 0.22f, 0.15f));
		mapDepot.orb = MetalStorage.P(PrimitiveType.Sphere, gameObject.transform, new Vector3(0f, oil ? 6.6f : 5.4f, 0f), Vector3.one * 0.7f, Color.grey).transform;
		FieldGeometry.Prop(mapDepot);
		return mapDepot;
	}

	private void Update()
	{
		float deltaTime = Time.deltaTime;
		if (player == null)
		{
			player = ((PlayerController.Me != null) ? PlayerController.Me : Object.FindFirstObjectByType<PlayerController>());
		}
		Vector3 position = base.transform.position;
		int num = 0;
		foreach (Zombie item in Zombie.All)
		{
			if (!(item == null) && item.team < 0 && (item.transform.position - position).sqrMagnitude <= 49f)
			{
				num++;
			}
		}
		NearZombies = num;
		bool flag = player != null && !player.IsDead && (player.transform.position - position).sqrMagnitude <= 49f;
		if (IsOil && Opened && !zombieHeld)
		{
			if (num >= 2 && !flag)
			{
				zcap += deltaTime;
				if (zcap >= 8f)
				{
					zombieHeld = true;
					Opened = false;
					Open = 0f;
					zcap = 0f;
					ZombieArmor.Call(position, Lang.T("Зомби захватили нефтехран", "Zombies took the oil depot"));
				}
			}
			else
			{
				zcap = Mathf.Max(0f, zcap - deltaTime);
			}
		}
		if (Opened)
		{
			zombieHeld = false;
		}
		if (Opened)
		{
			Fill(deltaTime);
		}
		if (Stock > 0f)
		{
			if (!Opened)
			{
				if (flag && num == 0)
				{
					Open += deltaTime;
					if (Open >= 3f)
					{
						Opened = true;
						Open = 3f;
						Effects.Upgrade(position + Vector3.up * 4f);
					}
				}
				else
				{
					Open = Mathf.Max(0f, Open - deltaTime * 0.6f);
				}
			}
			else if (flag && num == 0)
			{
				flowAcc += 500f * deltaTime;
				int num2 = Mathf.Min(Mathf.FloorToInt(flowAcc), Mathf.FloorToInt(Stock));
				if (num2 > 0)
				{
					int b = (IsOil ? (PlayerController.OilMax - player.Oil) : (PlayerController.MetalMax - player.Metal));
					int num3 = Mathf.Min(num2, Mathf.Max(0, b));
					if (num3 > 0)
					{
						if (IsOil)
						{
							player.AddOil(num3);
						}
						else
						{
							player.AddMetal(num3);
						}
						Stock -= num3;
					}
					flowAcc -= num2;
				}
			}
			else
			{
				flowAcc = 0f;
			}
		}
		phase += deltaTime;
		Animate(flag);
	}

	private void Fill(float dt)
	{
		if (Time.time >= nextScan)
		{
			nextScan = Time.time + 0.4f + Random.value * 0.2f;
			if (IsOil)
			{
				OilPipe.CollectSources(base.transform.position, oilSrc, null, 4f);
				for (int num = oilSrc.Count - 1; num >= 0; num--)
				{
					if (oilSrc[num] is OilHub || oilSrc[num] is OilStorage)
					{
						oilSrc.RemoveAt(num);
					}
				}
				Fed = oilSrc.Count > 0;
			}
			else
			{
				Conveyor.CollectSources(base.transform.position, metalSrc);
				for (int num2 = metalSrc.Count - 1; num2 >= 0; num2--)
				{
					if (metalSrc[num2] is MetalStorage)
					{
						metalSrc.RemoveAt(num2);
					}
				}
				Fed = metalSrc.Count > 0;
			}
		}
		float num3 = Mathf.Min(60f * dt, Cap - Stock);
		if (num3 <= 0f)
		{
			return;
		}
		if (IsOil)
		{
			foreach (IOilSource item in oilSrc)
			{
				if (num3 <= 0f)
				{
					break;
				}
				if (item != null && item.OilActive)
				{
					float num4 = item.DrawOil(num3);
					Stock += num4;
					num3 -= num4;
				}
			}
			return;
		}
		foreach (IMetalSource item2 in metalSrc)
		{
			if (num3 <= 0f)
			{
				break;
			}
			if (item2 != null && item2.MetalActive)
			{
				float num5 = item2.DrawMetal(num3);
				Stock += num5;
				num3 -= num5;
			}
		}
	}

	private void Animate(bool here)
	{
		if (orb != null)
		{
			Color c = ((Stock <= 0f) ? new Color(0.25f, 0.25f, 0.25f) : ((!Opened) ? new Color(0.65f, 0.65f, 0.65f) : (IsOil ? new Color(1f, 0.6f, 0.15f) : new Color(0.55f, 0.8f, 1f))));
			GameBootstrap.SetColor(orb.gameObject, c);
			float num = 0.7f + ((Opened && Stock > 0f && here) ? (Mathf.Abs(Mathf.Sin(phase * 6f)) * 0.25f) : 0f);
			orb.localScale = new Vector3(num, num, num);
		}
	}
}
