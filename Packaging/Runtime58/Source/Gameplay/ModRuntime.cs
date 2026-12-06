using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public static class ModRuntime
{
	private class Rule
	{
		public string evt;

		public readonly List<KeyValuePair<string, float>> actions = new List<KeyValuePair<string, float>>();
	}

	private static readonly CultureInfo CI = CultureInfo.InvariantCulture;

	public static float WallHpMult = 1f;

	public static float RpgDmgMult = 1f;

	public static float TurretDmgMult = 1f;

	public static float PlayerHpMult = 1f;

	public static float PlayerSpeedMult = 1f;

	public static float DispenserHpMult = 1f;

	private static readonly List<Rule> rules = new List<Rule>();

	public static bool Active { get; private set; }

	public static int RuleCount { get; private set; }

	public static string ModsDir
	{
		get
		{
			string text = Path.Combine(SaveSystem.BaseDir, "mods");
			try
			{
				if (!Directory.Exists(text))
				{
					Directory.CreateDirectory(text);
				}
			}
			catch
			{
			}
			return text;
		}
	}

	public static void Load()
	{
		rules.Clear();
		WallHpMult = (RpgDmgMult = (TurretDmgMult = (PlayerHpMult = (PlayerSpeedMult = (DispenserHpMult = 1f)))));
		Active = false;
		RuleCount = 0;
		try
		{
			string path = Path.Combine(SaveSystem.BaseDir, "mods");
			if (!Directory.Exists(path))
			{
				return;
			}
			string[] files = Directory.GetFiles(path, "*.zmod");
			for (int i = 0; i < files.Length; i++)
			{
				string[] array = File.ReadAllLines(files[i]);
				for (int j = 0; j < array.Length; j++)
				{
					string text = array[j].Trim();
					if (text.Length == 0 || text[0] == '#' || text.StartsWith("ZMOD", StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					string[] array2 = text.Split(new char[2] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
					if (array2.Length < 1)
					{
						continue;
					}
					Rule rule = new Rule
					{
						evt = array2[0].ToUpperInvariant()
					};
					for (int k = 1; k < array2.Length; k++)
					{
						int num = array2[k].IndexOf(':');
						string key = ((num >= 0) ? array2[k].Substring(0, num) : array2[k]).ToUpperInvariant();
						float result = 0f;
						if (num >= 0)
						{
							float.TryParse(array2[k].Substring(num + 1), NumberStyles.Float, CI, out result);
						}
						rule.actions.Add(new KeyValuePair<string, float>(key, result));
					}
					rules.Add(rule);
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[zmod] load: " + ex.Message);
		}
		RuleCount = rules.Count;
		Active = rules.Count > 0;
		foreach (Rule rule2 in rules)
		{
			foreach (KeyValuePair<string, float> action in rule2.actions)
			{
				ApplyMult(action.Key, action.Value);
			}
		}
	}

	private static void ApplyMult(string action, float v)
	{
		switch (action)
		{
		case "WALL_HP_MULT":
			if (v > 0f)
			{
				WallHpMult = v;
			}
			break;
		case "RPG_DMG_MULT":
			if (v > 0f)
			{
				RpgDmgMult = v;
			}
			break;
		case "TURRET_DMG_MULT":
			if (v > 0f)
			{
				TurretDmgMult = v;
			}
			break;
		case "PLAYER_HP_MULT":
			if (v > 0f)
			{
				PlayerHpMult = v;
			}
			break;
		case "PLAYER_SPEED_MULT":
			if (v > 0f)
			{
				PlayerSpeedMult = v;
			}
			break;
		case "DISPENSER_HP_MULT":
			if (v > 0f)
			{
				DispenserHpMult = v;
			}
			break;
		}
	}

	public static void OnGameStart()
	{
		Fire("GAME_START");
	}

	public static void OnWaveStart()
	{
		Fire("WAVE_START");
	}

	public static void OnWaveClear()
	{
		Fire("WAVE_CLEAR");
	}

	public static void OnZombieKilled()
	{
		Fire("ZOMBIE_KILLED");
	}

	public static void OnPlayerDamaged()
	{
		Fire("PLAYER_DAMAGED");
	}

	public static void OnPlayerDied()
	{
		Fire("PLAYER_DIED");
	}

	public static void OnBuildingBuilt()
	{
		Fire("BUILDING_BUILT");
	}

	private static void Fire(string evt)
	{
		if (!Active)
		{
			return;
		}
		PlayerController playerController = null;
		foreach (Rule rule in rules)
		{
			if (rule.evt != evt)
			{
				continue;
			}
			foreach (KeyValuePair<string, float> action in rule.actions)
			{
				if (!action.Key.EndsWith("_MULT"))
				{
					if (playerController == null)
					{
						playerController = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
					}
					RunInstant(action.Key, action.Value, playerController);
				}
			}
		}
	}

	private static void RunInstant(string action, float v, PlayerController p)
	{
		int num = Mathf.RoundToInt(v);
		switch (action)
		{
		case "GIVE_METAL":
			if (p != null)
			{
				p.AddMetal(num);
			}
			break;
		case "GIVE_OIL":
			if (p != null)
			{
				p.AddOil(num);
			}
			break;
		case "GIVE_AMMO":
			if (p != null)
			{
				p.AddAmmo(num);
			}
			break;
		case "HEAL_PLAYER":
			if (p != null)
			{
				p.Heal(num);
			}
			break;
		case "DAMAGE_PLAYER":
			if (p != null)
			{
				p.TakeDamage(v);
			}
			break;
		case "ADD_SCORE":
			if (p != null)
			{
				p.Score += num;
			}
			break;
		case "DAMAGE_ZOMBIES":
		{
			foreach (Zombie item in new List<Zombie>(Zombie.All))
			{
				if (item != null)
				{
					item.TakeDamage(v);
				}
			}
			break;
		}
		case "KILL_ALL_ZOMBIES":
		{
			foreach (Zombie item2 in new List<Zombie>(Zombie.All))
			{
				if (item2 != null)
				{
					item2.TakeDamage(999999f);
				}
			}
			break;
		}
		case "SPAWN_ZOMBIE":
			SpawnZombie(Mathf.Clamp(num, 0, 4), p);
			break;
		case "SPAWN_HORDE":
		{
			for (int i = 0; i < Mathf.Clamp(num, 1, 40); i++)
			{
				SpawnZombie(0, p);
			}
			break;
		}
		}
	}

	private static void SpawnZombie(int kind, PlayerController p)
	{
		Vector3 obj = ((p != null) ? p.transform.position : Vector3.zero);
		Vector2 vector = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(18f, 40f);
		Vector3 pos = obj + new Vector3(vector.x, 0f, vector.y);
		pos.y = GameBootstrap.Hill(pos.x, pos.z) + 1f;
		Zombie.Create(pos, (Zombie.Kind)kind);
	}
}
