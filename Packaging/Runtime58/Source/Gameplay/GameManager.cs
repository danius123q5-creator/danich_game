using System.Collections.Generic;
using UnityEngine;

public partial class GameManager : MonoBehaviour
{
	public static GameManager Instance;

	public float FirstPrepTime = 400f;

	public float PrepTime = 120f;

	public float SpawnInterval = 0.6f;

	public int MaxAlive = 120;

	public float SpawnRadius = 40f;

	public int BaseZombies = 6;

	public int PerWave = 6;

	public float BirdInterval = 13f;

	private float nextBird;

	public static bool LandscapeChanged;

	public int zombiesToSpawn;

	private int aliveCount;

	private float nextSpawn;

	private float noDispTimer;

	public PlayerController player;

	private int spawnQueue;

	private int clearStreak;

	public int EvacWave
	{
		get
		{
			if (!GameRoot.Hardcore)
			{
				return 60;
			}
			return 66;
		}
	}

	public int WaveNumber { get; private set; }

	public bool IsPrep { get; private set; } = true;

	public float PhaseTimeLeft { get; private set; }

	public int ZombiesLeft => zombiesToSpawn + aliveCount;

	internal int DefenseClearStreak => clearStreak;

	public static float ResourceWaveMult()
	{
		GameManager instance = Instance;
		int num = ((instance != null) ? instance.WaveNumber : 0);
		return 1f + Mathf.Min(1.5f, (float)Mathf.Max(0, num - 10) * 0.05f);
	}

	private void Awake()
	{
		Instance = this;
		LandscapeChanged = false;
	}

	private void Start()
	{
		player = Object.FindFirstObjectByType<PlayerController>();
		IsPrep = true;
		PhaseTimeLeft = FirstPrepTime;
		int num;
		if (CustomMapRuntime.Document == null && !GameRoot.IsPvp && !GameRoot.IsTutorial && !GameRoot.IsZvZ)
		{
			if (LanManager.Instance != null && LanManager.Instance.Active)
			{
				num = (LanManager.Instance.IsHost ? 1 : 0);
				if (num == 0)
				{
					goto IL_0095;
				}
			}
			else
			{
				num = 1;
			}
			if (Refinery.All.Count == 0)
			{
				Refinery.SpawnAll();
			}
		}
		else
		{
			num = 0;
		}
		goto IL_0095;
		IL_0095:
		if (num != 0 && OreMine.All.Count == 0)
		{
			OreMine.SpawnAll();
		}
		if (num != 0 && MapDepot.All.Count == 0)
		{
			MapDepot.SpawnAll();
		}
		ModRuntime.OnGameStart();
	}

	private void Update()
	{
		if (!FieldLoad.Active)
		{
			long t = HitchProbe.T();
			UpdateBody();
			HitchProbe.Add("волны", t);
		}
	}

	internal bool HadResourceSource;
    private float nextSourceCheck;
    internal static bool SupplyShortage(int metal,int oil,int petrol,bool hadSource,bool hasSource)
    {
        return (metal==0 && oil==0 && petrol==0) || (hadSource && !hasSource);
    }
    private static bool HasResourceSource()
    {
        foreach(var mine in OreMine.All) if(mine && mine.Captured) return true;
        foreach(var refinery in Refinery.All) if(refinery && refinery.Captured) return true;
        foreach(var source in OilSources.All) if(source is OilDerrick well && well && well.Team==0 && well.OilActive) return true;
        foreach(var source in MetalSources.All) if(source is MetalDrill drill && drill && drill.Team==0 && drill.MetalActive) return true;
        return false;
    }
    private void CheckResourceSupply()
    {
        if(!GameRoot.IsPlaying || !Achievements.InOrdinaryDefense || player.IsDead || Achievements.HasAward("base-supply-shortage")) return;
        if(player.Metal==0 && player.Oil==0 && player.Petrol==0) { Achievements.Unlock("base-supply-shortage"); return; }
        if(Time.time < nextSourceCheck) return;
        nextSourceCheck=Time.time+.25f;
        bool supplied=HasResourceSource();
        if(SupplyShortage(player.Metal,player.Oil,player.Petrol,HadResourceSource,supplied)) Achievements.Unlock("base-supply-shortage");
        HadResourceSource |= supplied;
    }
    private void UpdateBody()
	{
		if (FieldDefeat.Active() || GameRoot.IsPvp || GameRoot.IsTutorial || GameRoot.IsZvZ || (LanManager.Instance != null && LanManager.Instance.Active && !LanManager.Instance.IsHost) || EndgameCinematic.Active)
		{
			return;
		}
		if (player == null)
		{
			player = Object.FindFirstObjectByType<PlayerController>();
			if (player == null)
			{
				return;
			}
		}
		CheckResourceSupply();
		aliveCount = Zombie.All.Count;
		FieldWaveRecovery.Tick(this);
		Achievements.Tick(WaveNumber, player.Score, Buildable.All.Count);
		if (GameRoot.IsPlaying)
		{
			Achievements.DefenseAward("base-map");
		}
		if (Dispenser.BaseEstablished && !GameRoot.BaseLost && !EndgameCinematic.Active && !GameRoot.IsZvZ && !GameRoot.IsPvp && !GameRoot.Sandbox && !GameRoot.Infinite)
		{
			if (Dispenser.AliveCount() == 0)
			{
				noDispTimer += Time.deltaTime;
				if (noDispTimer > 1.5f)
				{
					GameRoot.BaseLost = true;
				}
			}
			else
			{
				noDispTimer = 0f;
			}
		}
		bool isPlaying = GameRoot.IsPlaying;
		if (IsPrep)
		{
			if (isPlaying && Input.GetKeyDown(KeyCode.J))
			{
				StartWaveEarly();
			}
			if (!GameRoot.Sandbox)
			{
				PhaseTimeLeft -= Time.deltaTime;
			}
			if (PhaseTimeLeft <= 0f)
			{
				StartWave();
			}
			return;
		}
		if (isPlaying && Input.GetKeyDown(KeyCode.K))
		{
			Surrender();
			return;
		}
		if (zombiesToSpawn > 0 && aliveCount < MaxAlive && Time.time >= nextSpawn)
		{
			nextSpawn = Time.time + ((WaveNumber >= 36) ? (SpawnInterval * 0.5f) : SpawnInterval);
			int num = Mathf.Min((WaveNumber >= 36) ? 16 : ((WaveNumber >= 25) ? 8 : 5), Mathf.Min(zombiesToSpawn, MaxAlive - aliveCount));
			spawnQueue += num;
		}
		if (spawnQueue > 0)
		{
			int num2 = Mathf.Min(3, Mathf.Min(spawnQueue, Mathf.Min(zombiesToSpawn, MaxAlive - aliveCount)));
			for (int i = 0; i < num2; i++)
			{
				SpawnZombie();
				aliveCount++;
			}
			spawnQueue = ((num2 > 0) ? (spawnQueue - num2) : 0);
		}
		if (Time.time >= nextBird && aliveCount < MaxAlive)
		{
			nextBird = Time.time + BirdEvery();
			int num3 = Mathf.Clamp(1 + WaveNumber / 3, 1, 8);
			for (int j = 0; j < num3; j++)
			{
				if (aliveCount >= MaxAlive)
				{
					break;
				}
				Bird.SpawnOver(player);
			}
		}
		if (zombiesToSpawn <= 0 && aliveCount == 0)
		{
			WaveComplete();
		}
	}

	private void StartWave()
	{
		WaveNumber++;
		ModRuntime.OnWaveStart();
		QuestSystem.OnWaveReached(WaveNumber);
		if (WaveNumber >= EvacWave && !GameRoot.Infinite)
		{
			EndgameCinematic.Begin();
			return;
		}
		int num = BaseZombies + WaveNumber * PerWave;
		if (WaveNumber > 20)
		{
			num += (WaveNumber - 20) * (WaveNumber - 20) / 4;
		}
		if (WaveNumber > 30)
		{
			num += (WaveNumber - 30) * (WaveNumber - 30) / 2;
		}
		num = Mathf.Max(1, Mathf.RoundToInt((float)num * GameRoot.DiffCount));
		zombiesToSpawn = num;
		int max = ((WaveNumber >= 36) ? 340 : 220);
		MaxAlive = Mathf.Clamp(120 + Mathf.Max(0, WaveNumber - 15) * 5, 120, max);
		IsPrep = false;
		nextBird = Time.time + BirdEvery();
		if (WaveNumber >= 12 && WaveNumber % 4 == 0)
		{
			SpawnDroneRaid();
		}
		int num2 = SupplyPlaneCount(WaveNumber);
		for (int i = 0; i < num2; i++)
		{
			SupplyPlane.SpawnOver(player);
		}
	}

	private static int SupplyPlaneCount(int w)
	{
		if (w >= 54)
		{
			return 5;
		}
		if (w >= 50)
		{
			return 4;
		}
		if (w >= 47)
		{
			return 3;
		}
		if (w >= 43)
		{
			return 2;
		}
		if (w >= 37)
		{
			return 1;
		}
		return 0;
	}

	private Vector3 BaseCentre()
	{
		if (!GameBootstrap.HasBaseSpawn)
		{
			if (!(player != null))
			{
				return Vector3.zero;
			}
			return player.transform.position;
		}
		return GameBootstrap.BaseSpawn;
	}

	private void SpawnAirRaid()
	{
		Vector3 vector = BaseCentre();
		int num = Mathf.Clamp(2 + (WaveNumber - 24) / 6, 2, 4);
		for (int i = 0; i < num; i++)
		{
			Vector2 vector2 = Random.insideUnitCircle * 22f;
			Bomber.SpawnEnemy(vector + new Vector3(vector2.x, 0f, vector2.y));
		}
	}

	private void SpawnDroneRaid()
	{
		Vector3 baseCentre = BaseCentre();
		int num = Mathf.Clamp(2 + (WaveNumber - 12) / 5, 2, 6);
		for (int i = 0; i < num; i++)
		{
			EnemyDrone.Spawn(baseCentre);
		}
	}

	private float BirdEvery()
	{
		return Mathf.Max(4f, BirdInterval - (float)WaveNumber * 0.7f);
	}

	internal bool StartWaveEarly()
	{
		if (!IsPrep || PhaseTimeLeft <= 0f)
		{
			return false;
		}
		if (!GameRoot.Sandbox)
		{
			int delta = 40 + Mathf.RoundToInt(PhaseTimeLeft * 0.6f);
			foreach (PlayerController item in PlayerController.All)
			{
				item.AddMetal(delta);
			}
			if (player != null)
			{
				Effects.Upgrade(player.transform.position + Vector3.up);
			}
		}
		Achievements.DefenseAward("base-early");
		PhaseTimeLeft = 0f;
		return true;
	}

	internal void RestoreDefenseClearStreak(int streak)
	{
		clearStreak = Mathf.Clamp(streak, 0, WaveNumber);
		Achievements.RecordProgress("base-survive", clearStreak);
	}

	internal void RecordDefenseDeath()
	{
		clearStreak = 0;
		Achievements.DefenseAward("base-death");
	}

	internal void Surrender()
	{
		if (IsPrep)
		{
			return;
		}
		clearStreak = 0;
		Achievements.DefenseAward("base-surrender");
		foreach (Zombie item in new List<Zombie>(Zombie.All))
		{
			if (item != null && item.team < 0)
			{
				item.TakeDamage(999999f);
			}
		}
		zombiesToSpawn = 0;
		foreach (PlayerController item2 in PlayerController.All)
		{
			if (!(item2 == null))
			{
				item2.AddMetal(-item2.Metal);
				item2.AddOil(-item2.Oil);
				Effects.AirBlast(item2.transform.position + Vector3.up * 1f, 6f);
			}
		}
		IsPrep = true;
		PhaseTimeLeft = PrepTime;
	}

	private void WaveComplete()
	{
		if (Achievements.InOrdinaryDefense && player != null && !player.IsDead)
		{
			clearStreak++;
			if (clearStreak >= 10)
			{
				Achievements.Unlock("base-survive");
			}
			else
			{
				Achievements.RecordProgress("base-survive", clearStreak);
			}
		}
		int delta = Mathf.RoundToInt((float)(60 + WaveNumber * 30 + WaveNumber / 10 * 300) * GameRoot.IncomeMult);
		foreach (PlayerController item in PlayerController.All)
		{
			item.AddMetal(delta);
		}
		ModRuntime.OnWaveClear();
		IsPrep = true;
		PhaseTimeLeft = PrepTime + GameRoot.DiffBreathe;
	}

	public static int CaptureMetalReward()
	{
		GameManager instance = Instance;
		int num = ((instance != null) ? instance.WaveNumber : 0);
		return Mathf.RoundToInt((float)(677 + num / 10 * 700) * GameRoot.IncomeMult);
	}

	public void SetWave(int w)
	{
		WaveNumber = Mathf.Max(0, w);
	}

	public void DebugClearWave()
	{
		foreach (Zombie item in new List<Zombie>(Zombie.All))
		{
			if (item != null)
			{
				item.TakeDamage(999999f);
			}
		}
		zombiesToSpawn = 0;
		if (!IsPrep)
		{
			IsPrep = true;
			PhaseTimeLeft = PrepTime;
		}
	}

	public void DebugSkipPrep()
	{
		if (IsPrep)
		{
			PhaseTimeLeft = 0f;
		}
	}

	public void DebugAddWaves(int n)
	{
		WaveNumber = Mathf.Max(0, WaveNumber + n);
	}

	public void ApplyNetWave(int wave, bool prep, float timeLeft, int alive)
	{
		WaveNumber = wave;
		IsPrep = prep;
		PhaseTimeLeft = timeLeft;
		zombiesToSpawn = 0;
		aliveCount = alive;
	}

	private void SpawnZombie()
	{
		float minimum = Mathf.Min(170f, 50f + (float)WaveNumber * 3.2f);
		Zombie zombie = Zombie.Create(MapLandscape.EnemySpawn(player.transform.position, minimum, Random.value < 0.6f), PickKind());
		if (zombie != null)
		{
			zombie.Siege = Random.value < BaseSiege.Share(WaveNumber);
		}
		zombiesToSpawn--;
	}

	private Zombie.Kind PickKind()
	{
		if (WaveNumber >= 15 && Random.value < Mathf.Min(0.06f, 0.015f + (float)(WaveNumber - 15) * 0.002f))
		{
			return Zombie.Kind.Brute;
		}
		if (DayNight.IsNight && WaveNumber >= 2 && Random.value < 0.32f)
		{
			float value = Random.value;
			if (WaveNumber >= 5 && value < 0.2f)
			{
				return Zombie.Kind.Howler;
			}
			if (!(value < 0.62f))
			{
				return Zombie.Kind.Crawler;
			}
			return Zombie.Kind.Shade;
		}
		float value2 = Random.value;
		if (WaveNumber >= 8 && value2 < 0.1f)
		{
			return Zombie.Kind.Screamer;
		}
		if (WaveNumber >= 12 && value2 < 0.22f)
		{
			return Zombie.Kind.Bloater;
		}
		if (WaveNumber >= 3 && value2 < 0.35f)
		{
			return Zombie.Kind.Runner;
		}
		if (WaveNumber >= 4 && value2 < 0.46f)
		{
			return Zombie.Kind.Grenadier;
		}
		if (WaveNumber >= 3 && value2 < 0.6f)
		{
			return Zombie.Kind.Tank;
		}
		if (WaveNumber >= 2 && value2 < 0.78f)
		{
			return Zombie.Kind.Pistol;
		}
		return Zombie.Kind.Normal;
	}

	public void OnZombieKilled(PlayerController killer)
	{
		if (killer != null)
		{
			killer.Score++;
		}
		ModRuntime.OnZombieKilled();
	}
}
